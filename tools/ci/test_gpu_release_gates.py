import copy
import hashlib
import json
import os
from pathlib import Path
import tempfile
import unittest
from unittest.mock import patch

import gpu_release_gates as gates

SHA='a'*40
ADAPTER='NVIDIA GeForce RTX 2080 SUPER'
LEGACY_RUN='historical-aws-campaign-1234abcd'


def receipt(target='windows-x64'):
    """A bound workstation receipt (hash-checked against the host receipt only by inspect())."""
    device={'adapter':ADAPTER,'deviceType':'DiscreteGpu','driver':'vulkan'}
    comparisons=[{'name':f'run-{i}/{name}',**({'passed':True}if name.startswith('control-')else{'exitCode':0})}
                 for i in (0,1)for name in ('same-draw','fresh-target','control-dof','control-mirror')]
    comparisons.append({'name':'fresh-process','exitCode':0})
    return {'schemaVersion':1,'target':target,'source':SHA,'archiveSha256':'a','downloadSha256':'b','serverSha256':'c',
            'renderFingerprint':'fp','passed':True,'primaryDriver':'vulkan','effectiveSamples':2,'devices':[device],
            'qualificationHost':'workstation','hostVerified':True,'hostReceiptSha256':'0'*64,'qualificationRunId':'777',
            'diagnosticRepeats':{'failures':[],'cases':{}},
            'primaryHigh':{'passed':True,'revision':SHA,'archiveSha256':'a','downloadSha256':'b',
                           'runs':[{'exitCode':0,'runtimeErrors':[],'validationErrors':[],'meshInputsValidated':True,'device':device}for _ in (0,1)],
                           'comparisons':comparisons}}


def legacy_cleanup():
    return {'schemaVersion':1,'source':SHA,'runId':LEGACY_RUN,'passed':True,'leftovers':[],'errors':[]}


def legacy_receipt(target):
    """A historical (v0.45-v0.46) receipt bound to the retired AWS builder's cleanup audit."""
    data=receipt(target)
    for key in ('qualificationHost','hostVerified','hostReceiptSha256','qualificationRunId'):data.pop(key)
    data.update(cleanupAudited=True,cleanupSha256='0'*64,campaignRunId=LEGACY_RUN)
    return data


class GpuPromotionBoundary(unittest.TestCase):
    def inspect(self,data):return gates.inspect_receipt(data,'windows-x64',SHA,'a','b','c','fp')

    def test_no_gpu_receipt_fails_even_if_other_files_exist(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);(root/'Blast-Circuit-windows-x64-graphical.json').write_text('{}')
            with self.assertRaisesRegex(RuntimeError,'Missing mandatory GPU'):
                gates.inspect(root,'windows-x64',SHA,'a','b','c','fp')

    def test_exact_hardware_evidence_is_accepted(self):
        self.assertTrue(self.inspect(receipt())['passed'])

    def test_preliminary_or_unbound_receipt_cannot_qualify(self):
        data=receipt();data['hostVerified']=False
        with self.assertRaisesRegex(RuntimeError,'workstation host receipt'):self.inspect(data)
        # The retired AWS cleanup binding never satisfies promotion; only verify-published of history.
        with self.assertRaisesRegex(RuntimeError,'workstation host receipt'):self.inspect(legacy_receipt('windows-x64'))

    def test_different_main_sha_or_any_payload_hash_fails(self):
        for field in ['source','archiveSha256','downloadSha256','serverSha256','renderFingerprint']:
            data=receipt();data[field]='different'
            with self.subTest(field=field),self.assertRaisesRegex(RuntimeError,'mismatch'):self.inspect(data)

    def test_software_and_paravirtual_are_never_physical_qualification(self):
        for adapter in ['Microsoft WARP','Microsoft Basic Render Driver','llvmpipe','lavapipe','Apple Paravirtual device','SwiftShader']:
            data=copy.deepcopy(receipt());data['devices'][0]['adapter']=adapter
            with self.subTest(adapter=adapter),self.assertRaisesRegex(RuntimeError,'physical'):self.inspect(data)
        data=copy.deepcopy(receipt());data['primaryHigh']['runs'][0]['device']['deviceType']='Cpu'
        with self.assertRaises(RuntimeError):self.inspect(data)

    def test_missing_repeat_effect_or_fresh_process_never_passes(self):
        for change in ['control','repeat','process']:
            data=copy.deepcopy(receipt())
            if change=='control':data['primaryHigh']['comparisons'][2]['passed']=False
            elif change=='repeat':data['primaryHigh']['comparisons'][0]['exitCode']=1
            else:data['primaryHigh']['runs'].pop()
            with self.subTest(change=change),self.assertRaises(RuntimeError):self.inspect(data)

    def test_graphical_receipt_is_bound_by_its_own_hash(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);output=bound_pair(root)
            (output/'Blast-Circuit-windows-x64-graphical.json').write_bytes(b'tampered')
            with self.assertRaisesRegex(RuntimeError,'differs'):gates.inspect(output,'windows-x64',SHA,'a','b','c','fp')

    def test_successful_gpu_workflow_for_other_main_sha_is_rejected(self):
        run={'head_repository':{'full_name':'o/r'},'head_sha':'b'*40,'path':'.github/workflows/gpu-qualification.yml',
             'head_branch':'main','event':'workflow_dispatch','status':'completed','conclusion':'success'}
        with self.assertRaisesRegex(RuntimeError,'main SHA'):gates.inspect_run(run,'o/r',SHA)

    def test_only_final_main_controller_not_raw_collector_can_supply_receipts(self):
        run={'head_repository':{'full_name':'o/r'},'head_sha':SHA,'path':'.github/workflows/gpu-qualification.yml',
             'head_branch':'main','event':'workflow_dispatch','status':'completed','conclusion':'success'}
        self.assertEqual(gates.inspect_run(run,'o/r',SHA),SHA)
        for changed in ({'path':'.github/workflows/gpu-once.yml'},{'head_branch':'qa/three-platform-release'},
                        {'head_repository':{'full_name':'fork/repo'}}):
            with self.subTest(changed=changed),self.assertRaises(RuntimeError):gates.inspect_run({**run,**changed},'o/r',SHA)

    def test_download_merges_real_two_artifact_shape_in_either_order(self):
        self.download_shared_host(mismatch=False)

    def test_download_rejects_different_shared_host_receipt_in_either_order(self):
        self.download_shared_host(mismatch=True)

    def download_shared_host(self,mismatch):
        for order in (('windows-x64','linux-x64'),('linux-x64','windows-x64')):
            with self.subTest(order=order),tempfile.TemporaryDirectory() as temporary:
                root=Path(temporary);destinations=[]
                run={'head_repository':{'full_name':'o/r'},'head_sha':SHA,'path':'.github/workflows/gpu-qualification.yml',
                     'head_branch':'main','event':'workflow_dispatch','status':'completed','conclusion':'success'}
                def gh(*args):
                    if args[0]=='api':return json.dumps(run)
                    destination=Path(args[args.index('--dir')+1]);destination.mkdir(exist_ok=True)
                    destinations.append(destination)
                    target=order[len(destinations)-1]
                    files={gates.receipt_name(target):target.encode(),
                           'Blast-Circuit-'+target+'-graphical.json':b'graphical',
                           gates.HOST_RECEIPT:(target.encode() if mismatch else b'identical host')}
                    for name,data in files.items():
                        path=destination/name
                        # gh's actual extractor refuses existing names, even for identical bytes.
                        with path.open('xb') as stream:stream.write(data)
                    return ''
                with patch.object(gates,'artifact_name',side_effect=[gates.artifact_name(t) for t in order]):
                    if mismatch:
                        with self.assertRaisesRegex(RuntimeError,'conflicting GPU artifact file'):
                            gates.download('o/r','123',SHA,root,gh)
                        self.assertEqual((root/gates.HOST_RECEIPT).read_bytes(),order[0].encode())
                    else:
                        gates.download('o/r','123',SHA,root,gh)
                        self.assertEqual((root/gates.HOST_RECEIPT).read_bytes(),b'identical host')
                        for target in order:self.assertEqual((root/gates.receipt_name(target)).read_bytes(),target.encode())
                self.assertEqual(len(set(destinations)),2)



def workstation_receipt(target):
    """A staged (preliminary) receipt exactly as stage() writes it in a workstation job."""
    data=receipt(target)
    data.update(hostVerified=False,graphicalSha256=hashlib.sha256(b'graphical-'+target.encode()).hexdigest())
    data.pop('hostReceiptSha256')
    return data


def jobs(**override):
    rows=[{'target':'windows-x64','jobId':1,'runnerName':'blast-gpu-windows-1764400000-ab12','labels':['self-hosted','blast-gpu','Windows','X64'],
           'conclusion':'success'},
          {'target':'linux-x64','jobId':2,'runnerName':'blast-gpu-linux-1764400000-cd34','labels':['self-hosted','blast-gpu','Linux','X64'],
           'conclusion':'success'}]
    for row in rows:row.update(override.get(row['target'],{}))
    return rows


def stage_both(root):
    """Both staged workstation receipts, as the two native jobs upload them for finalization."""
    for target in gates.WORKSTATION_TARGETS:
        folder=root/('gpu-release-'+target);folder.mkdir()
        (folder/gates.receipt_name(target)).write_text(json.dumps(workstation_receipt(target)))
        (folder/('Blast-Circuit-'+target+'-graphical.json')).write_bytes(b'graphical-'+target.encode())


def bound_pair(root):
    stage_both(root)
    return gates.bind_host(root,root/'qualified',SHA,'777',jobs())


def legacy_windows(root):
    """Historical v0.46.0 shape, Windows half: bound to the retired AWS cleanup receipt."""
    raw=json.dumps(legacy_cleanup()).encode();graphical=b'graphical-windows-x64'
    data=legacy_receipt('windows-x64');data.update(cleanupSha256=hashlib.sha256(raw).hexdigest(),graphicalSha256=hashlib.sha256(graphical).hexdigest())
    files={gates.LEGACY_CLEANUP_RECEIPT:raw,gates.receipt_name('windows-x64'):json.dumps(data).encode(),
           'Blast-Circuit-windows-x64-graphical.json':graphical}
    for name,content in files.items():(Path(root)/name).write_bytes(content)
    return files


def legacy_linux_host(root):
    """Historical v0.46.0 shape, Linux half: a host receipt naming only the Linux job."""
    host={'schemaVersion':1,'source':SHA,'host':gates.WORKSTATION_HOST,'runId':'777','runnerMode':'jit-single-use',
          'jobs':[{k:v for k,v in jobs()[1].items()}],'devices':[ADAPTER],'passed':True,'errors':[]}
    raw=json.dumps(host).encode();graphical=b'graphical-linux-x64'
    data=receipt('linux-x64');data.update(hostReceiptSha256=hashlib.sha256(raw).hexdigest(),graphicalSha256=hashlib.sha256(graphical).hexdigest())
    files={gates.HOST_RECEIPT:raw,gates.receipt_name('linux-x64'):json.dumps(data).encode(),'Blast-Circuit-linux-x64-graphical.json':graphical}
    for name,content in files.items():(Path(root)/name).write_bytes(content)
    return files


class WorkstationHostBinding(unittest.TestCase):
    def test_preliminary_workstation_receipt_cannot_promote(self):
        for target in gates.WORKSTATION_TARGETS:
            with self.subTest(target=target),self.assertRaisesRegex(RuntimeError,'workstation host receipt'):
                gates.inspect_receipt(workstation_receipt(target),target,SHA,'a','b','c','fp')

    def test_both_bound_receipts_pass_promotion_inspection(self):
        self.assertEqual(gates.WORKSTATION_TARGETS,('windows-x64','linux-x64'))
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);output=bound_pair(root)
            self.assertEqual(gates.bound_receipts(output),[gates.HOST_RECEIPT])
            self.assertEqual(sorted(path.name for path in output.iterdir()),
                             sorted([gates.HOST_RECEIPT,*(name for target in gates.WORKSTATION_TARGETS for name in
                                     (gates.receipt_name(target),'Blast-Circuit-'+target+'-graphical.json'))]))
            for target in gates.WORKSTATION_TARGETS:
                self.assertIs(gates.inspect(output,target,SHA,'a','b','c','fp')['hostVerified'],True)
            host=json.loads((output/gates.HOST_RECEIPT).read_text())
            self.assertEqual([row['target']for row in host['jobs']],['windows-x64','linux-x64'])
            self.assertEqual(host['devices'],[ADAPTER])
            self.assertEqual(host['runnerMode'],'jit-single-use')
            with self.assertRaises(FileExistsError):gates.bind_host(root,output,SHA,'777',jobs())

    def test_burbi_assignment_rejects_old_hardware_or_wrong_labels(self):
        from gpu_linux import ADAPTERS
        expected = ADAPTERS['burbi-box']
        for label, adapter in [('blast-gpu-burbi', expected), ('blast-gpu-burbi', 'Tesla T4'),
                               ('blast-gpu-t4', expected), ('blast-gpu', expected)]:
            with self.subTest(label=label, adapter=adapter), tempfile.TemporaryDirectory() as temporary:
                root = Path(temporary)
                stage_both(root)
                path = root/'gpu-release-linux-x64'/gates.receipt_name('linux-x64')
                path.write_text(path.read_text().replace(ADAPTER, adapter))
                rows = jobs(**{'linux-x64': {'runnerName': 'blast-burbi-linux-123-ab12',
                                             'labels': ['self-hosted', label, 'Linux', 'X64']}})
                if label == 'blast-gpu-burbi' and adapter == expected:
                    gates.bind_host(root, root/'q', SHA, '777', rows)
                    gates.inspect(root/'q', 'linux-x64', SHA, 'a', 'b', 'c', 'fp')
                else:
                    with self.assertRaises(RuntimeError):
                        gates.bind_host(root, root/'q', SHA, '777', rows)

    def test_t4_runner_requires_its_label_and_real_t4_receipts(self):
        for label, adapter in [('blast-gpu-t4', 'Tesla T4'), ('blast-gpu', 'Tesla T4'), ('blast-gpu-t4', 'RTX 3090')]:
            with self.subTest(label=label, adapter=adapter), tempfile.TemporaryDirectory() as temporary:
                root = Path(temporary)
                stage_both(root)
                path = root/'gpu-release-linux-x64'/gates.receipt_name('linux-x64')
                path.write_text(path.read_text().replace(ADAPTER, adapter))
                rows = jobs(**{'linux-x64': {'runnerName': 'blast-t4-linux-123-ab12',
                                             'labels': ['self-hosted', label, 'Linux', 'X64']}})
                if label == 'blast-gpu-t4' and adapter == 'Tesla T4':
                    gates.bind_host(root, root/'q', SHA, '777', rows)
                    gates.inspect(root/'q', 'linux-x64', SHA, 'a', 'b', 'c', 'fp')
                else:
                    with self.assertRaises(RuntimeError):
                        gates.bind_host(root, root/'q', SHA, '777', rows)

    def test_a_host_receipt_missing_either_job_never_qualifies(self):
        # The historical Linux-only host receipt shape is refused outside verify-published.
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);legacy_linux_host(root)
            with self.assertRaisesRegex(RuntimeError,'host receipt'):gates.inspect(root,'linux-x64',SHA,'a','b','c','fp')
            self.assertIs(gates.inspect(root,'linux-x64',SHA,'a','b','c','fp',legacy=True)['hostVerified'],True)

    def test_both_staged_receipts_are_required(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);stage_both(root)
            for path in (root/'gpu-release-windows-x64').iterdir():path.unlink()
            with self.assertRaises(FileNotFoundError):gates.bind_host(root,root/'q',SHA,'777',jobs())

    def test_foreign_failed_or_other_run_jobs_are_never_bound(self):
        for changed in ({'linux-x64':{'runnerName':'hosted-x'}},{'linux-x64':{'runnerName':'blast-gpu-windows-9'}},
                        {'windows-x64':{'runnerName':'blast-gpu-linux-9'}},{'windows-x64':{'runnerName':'GitHub Actions 3'}},
                        {'linux-x64':{'conclusion':'failure'}},{'windows-x64':{'conclusion':'cancelled'}}):
            with self.subTest(changed=changed),tempfile.TemporaryDirectory()as temporary:
                root=Path(temporary);stage_both(root)
                with self.assertRaisesRegex(RuntimeError,'workstation runner'):gates.bind_host(root,root/'q',SHA,'777',jobs(**changed))
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);stage_both(root)
            with self.assertRaisesRegex(RuntimeError,'workstation runner'):gates.bind_host(root,root/'q',SHA,'777',[])
            with self.assertRaisesRegex(RuntimeError,'workstation runner'):gates.bind_host(root,root/'q',SHA,'777',jobs()[1:])
            with self.assertRaisesRegex(RuntimeError,'not from this workstation run'):gates.bind_host(root,root/'q',SHA,'778',jobs())

    def test_tampered_or_mismatched_host_receipt_fails(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);output=bound_pair(root)
            path=output/gates.HOST_RECEIPT;host=json.loads(path.read_text())
            path.write_text(json.dumps({**host,'runId':'778'}))
            for target in gates.WORKSTATION_TARGETS:
                with self.subTest(target=target),self.assertRaisesRegex(RuntimeError,'host receipt'):
                    gates.inspect(output,target,SHA,'a','b','c','fp')
            path.unlink()
            with self.assertRaisesRegex(RuntimeError,'host receipt'):gates.inspect(output,'windows-x64',SHA,'a','b','c','fp')

    def test_a_rebound_host_receipt_without_the_windows_job_fails(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);output=bound_pair(root)
            path=output/gates.HOST_RECEIPT;host=json.loads(path.read_text())
            host['jobs']=[row for row in host['jobs']if row['target']!='windows-x64'];path.write_text(json.dumps(host))
            for target in gates.WORKSTATION_TARGETS:
                data=json.loads((output/gates.receipt_name(target)).read_text())
                data['hostReceiptSha256']=hashlib.sha256(path.read_bytes()).hexdigest()
                (output/gates.receipt_name(target)).write_text(json.dumps(data))
                with self.subTest(target=target),self.assertRaisesRegex(RuntimeError,'host receipt'):
                    gates.inspect(output,target,SHA,'a','b','c','fp')

    def test_run_jobs_reads_only_the_named_workstation_jobs(self):
        page={'jobs':[{'id':1,'name':'Workstation GPU linux-x64','runner_name':'blast-gpu-linux-1','labels':['blast-gpu'],
                       'conclusion':'success','started_at':'s','completed_at':'c'},
                      {'id':3,'name':'Some other windows-x64 job','runner_name':'GitHub Actions 2',
                       'labels':['windows-2025'],'conclusion':'success'},
                      {'id':4,'name':'Workstation GPU windows-x64','runner_name':'blast-gpu-windows-1','labels':['blast-gpu'],'conclusion':'success'},
                      {'id':2,'name':'select','runner_name':'GitHub Actions 1','labels':['ubuntu-24.04'],'conclusion':'success'}]}
        rows=gates.run_jobs('o/r','5',lambda *args:json.dumps([page]))
        self.assertEqual([(row['target'],row['runnerName'])for row in rows],
                         [('linux-x64','blast-gpu-linux-1'),('windows-x64','blast-gpu-windows-1')])


class StagingHost(unittest.TestCase):
    def test_receipts_are_staged_only_inside_a_workstation_job(self):
        for environment in ({},{'BLAST_GPU_HOST':'workstation'},{'GITHUB_RUN_ID':'777'},{'BLAST_GPU_HOST':'aws','GITHUB_RUN_ID':'777'}):
            with self.subTest(environment=environment),patch.dict(os.environ,environment,clear=True):
                with self.assertRaisesRegex(RuntimeError,'workstation GPU qualification job'):
                    gates.stage(Path('unused'),'windows-x64',SHA,'1')


class BoundReceiptShapes(unittest.TestCase):
    """Promotion/verification name exactly the bound receipts the target receipts reference."""

    def test_both_targets_share_the_one_host_receipt(self):
        with tempfile.TemporaryDirectory()as temporary:
            output=bound_pair(Path(temporary))
            for targets in (None,['windows-x64'],['linux-x64']):
                self.assertEqual(gates.bound_receipts(output,targets),[gates.HOST_RECEIPT])

    def test_missing_host_receipt_fails(self):
        with tempfile.TemporaryDirectory()as temporary:
            output=bound_pair(Path(temporary));(output/gates.HOST_RECEIPT).unlink()
            with self.assertRaisesRegex(RuntimeError,'missing its bound'):gates.bound_receipts(output)

    def test_no_receipt_or_an_unreferenced_or_legacy_receipt_is_refused(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary)
            with self.assertRaisesRegex(RuntimeError,'no target receipt'):gates.bound_receipts(root)
            legacy_windows(root)
            with self.assertRaisesRegex(RuntimeError,'workstation host receipt'):gates.bound_receipts(root)
            self.assertEqual(gates.bound_receipts(root,legacy=True),[gates.LEGACY_CLEANUP_RECEIPT])
            (root/gates.HOST_RECEIPT).write_text('{}')
            with self.assertRaisesRegex(RuntimeError,'unreferenced'):gates.bound_receipts(root,legacy=True)

    def test_historical_v046_shape_verifies_only_in_legacy_mode(self):
        with tempfile.TemporaryDirectory()as temporary:
            root=Path(temporary);legacy_windows(root);legacy_linux_host(root)
            self.assertEqual(gates.bound_receipts(root,legacy=True),sorted([gates.LEGACY_CLEANUP_RECEIPT,gates.HOST_RECEIPT]))
            self.assertIs(gates.inspect(root,'windows-x64',SHA,'a','b','c','fp',legacy=True)['cleanupAudited'],True)
            self.assertIs(gates.inspect(root,'linux-x64',SHA,'a','b','c','fp',legacy=True)['hostVerified'],True)
            with self.assertRaisesRegex(RuntimeError,'workstation host receipt'):gates.inspect(root,'windows-x64',SHA,'a','b','c','fp')
            with self.assertRaisesRegex(RuntimeError,'workstation host receipt'):gates.bound_receipts(root)
            cleanup=json.loads((root/gates.LEGACY_CLEANUP_RECEIPT).read_text())
            (root/gates.LEGACY_CLEANUP_RECEIPT).write_text(json.dumps({**cleanup,'leftovers':['x']}))
            with self.assertRaisesRegex(RuntimeError,'differs'):gates.inspect(root,'windows-x64',SHA,'a','b','c','fp',legacy=True)

    def test_legacy_mode_is_only_for_versions_before_workstation_only_qualification(self):
        for version,expected in (('0.45.0',True),('0.46.0',True),('0.46.3',True),('0.47.0',False),('1.0.0',False)):
            with self.subTest(version=version):self.assertIs(gates.legacy_release(version),expected)

    def test_download_merges_both_artifacts_without_conflict_in_either_order(self):
        with tempfile.TemporaryDirectory()as temporary:
            output=bound_pair(Path(temporary))
            def files(target):
                return {name:(output/name).read_bytes()for name in (gates.receipt_name(target),'Blast-Circuit-'+target+'-graphical.json',gates.HOST_RECEIPT)}
            contents={target:files(target)for target in gates.WORKSTATION_TARGETS}
            run={'head_repository':{'full_name':'o/r'},'head_sha':SHA,'path':'.github/workflows/gpu-qualification.yml',
                 'head_branch':'main','event':'workflow_dispatch','status':'completed','conclusion':'success'}
            for order in (('windows-x64','linux-x64'),('linux-x64','windows-x64')):
                with self.subTest(order=order),tempfile.TemporaryDirectory()as destination_root:
                    destination_root=Path(destination_root);calls=[]
                    def gh(*args):
                        if args[0]=='api':return json.dumps(run)
                        destination=Path(args[args.index('--dir')+1]);destination.mkdir(exist_ok=True)
                        calls.append(args[args.index('--name')+1])
                        for name,data in contents[order[len(calls)-1]].items():
                            with (destination/name).open('xb')as stream:stream.write(data)
                        return ''
                    with patch.object(gates,'artifact_name',side_effect=[gates.artifact_name(t)for t in order]):
                        gates.download('o/r','123',SHA,destination_root,gh)
                    self.assertEqual({path.name for path in destination_root.iterdir()},{path.name for path in output.iterdir()})
                    self.assertEqual(gates.bound_receipts(destination_root),[gates.HOST_RECEIPT])
                    for target in gates.WORKSTATION_TARGETS:
                        self.assertIs(gates.inspect(destination_root,target,SHA,'a','b','c','fp')['hostVerified'],True)


def run(index,crashed=False):
    """One repeat row as verify-desktop --repeat writes it (shape from run 41304300722)."""
    if crashed:
        return {'index':index,'runnerExitCode':1,'folder':'20261101T133641.306719Z-tour-09','passed':False,'exitCode':127,
                'assertions':None,'errors':['Godot did not write summary.json; inspect runtime.log for compile/launch errors'],
                'summaryPresent':False,'seconds':58.136,'crashed':True,
                'inferredSignal':{'signal':'SIGSEGV','source':'kernel segfault report','pid':34357,'comm':'BlastCircuit.x8'}}
    return {'index':index,'runnerExitCode':0,'passed':True,'exitCode':0,'assertions':923,'errors':[],'summaryPresent':True,
            'seconds':61.4,'crashed':False,'inferredSignal':None}


def repeats(case,count,crash_at=None):
    rows=[run(i,i==crash_at)for i in range(count)]
    passed=sum(r['passed']for r in rows);crashed=sum(r['crashed']for r in rows)
    return {'schemaVersion':1,'scenario':case,'requested':count,'runs':rows,'completed':count,'passed':passed,'crashed':crashed,
            'failed':count-passed-crashed,'allPassed':passed==count}


class DiagnosticRepeatGate(unittest.TestCase):
    """A failed diagnostic repeat inside an otherwise finished remaining phase can never qualify."""

    def linux_report(self,**override):
        import gpu_campaign
        report={'phase':'remaining','collectionComplete':True,'passed':False,
                'diagnosticRepeats':{case:repeats(case,count)for case,count,_ in gpu_campaign.LINUX_REPEATS}}
        report['diagnosticRepeats'].update(override);return report

    def test_clean_repeats_pass(self):
        self.assertEqual(gates.diagnostic_repeat_failures(self.linux_report(),'linux-x64'),[])

    def test_run_41304300722_shape_fails(self):
        import gpu_campaign
        case,count,_=next(row for row in gpu_campaign.LINUX_REPEATS if row[0]=='tour-09')
        failures=gates.diagnostic_repeat_failures(self.linux_report(**{case:repeats(case,count,crash_at=min(4,count-1))}),'linux-x64')
        self.assertEqual(len(failures),1);self.assertIn('1 crashed',failures[0])

    def test_missing_incomplete_or_errored_repeats_fail(self):
        import gpu_campaign
        case,count,_=gpu_campaign.LINUX_REPEATS[0]
        missing=self.linux_report();del missing['diagnosticRepeats'][case]
        short=self.linux_report(**{case:{**repeats(case,count),'runs':repeats(case,count)['runs'][:-1]}})
        errored=self.linux_report(**{case:{'error':'repeat receipt missing'}})
        for report in (missing,short,errored,{}):
            self.assertTrue(gates.diagnostic_repeat_failures(report,'linux-x64'),report.keys())

    def test_failed_repeats_write_a_failed_receipt_and_stop(self):
        import gpu_campaign
        case,count,_=next(row for row in gpu_campaign.LINUX_REPEATS if row[0]=='tour-09')
        with tempfile.TemporaryDirectory()as temporary:
            directory=Path(temporary);(directory/'gpu-campaign-linux-x64-remaining').mkdir()
            (directory/'gpu-campaign-linux-x64-remaining/campaign-result.json').write_text(
                json.dumps(self.linux_report(**{case:repeats(case,count,crash_at=min(4,count-1))})))
            graphical=directory/'Blast-Circuit-linux-x64-graphical.json';graphical.write_text('{}')
            output=directory/'gpu-release-linux-x64';output.mkdir()
            data=receipt('linux-x64');data.pop('diagnosticRepeats')
            with self.assertRaisesRegex(RuntimeError,'Diagnostic repeats failed'):
                gates.block_failed_repeats(directory,'linux-x64',data,graphical,output)
            written=json.loads((output/gates.receipt_name('linux-x64')).read_text())
        self.assertIs(written['passed'],False);self.assertTrue(written['diagnosticRepeats']['failures'])

    def test_receipts_without_a_clean_repeat_verdict_cannot_promote(self):
        for verdict in (None,{'failures':['tour-09: 5/6 passed, 1 crashed, 6 ran']}):
            data=receipt('linux-x64')
            if verdict is None:data.pop('diagnosticRepeats')
            else:data['diagnosticRepeats']=verdict
            with self.assertRaisesRegex(RuntimeError,'diagnostic-repeat verdict'):
                gates.inspect_receipt(data,'linux-x64',SHA,'a','b','c','fp',require_host=False)


if __name__=='__main__':
    unittest.main()
