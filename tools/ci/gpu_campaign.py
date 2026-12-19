#!/usr/bin/env python3
"""Bounded GPU collection in two stages; raw technical verdicts remain separate."""
import argparse,datetime,hashlib,json,os,platform,re,subprocess,sys,tempfile,time
from pathlib import Path
import crossplay_runtime,download_formats
import visual_parity

ROOT=Path(__file__).resolve().parents[2]

# Linux diagnostic repeats after runs 41285894565 and 41304300722 (tour-09 SIGSEGV in NVIDIA's driver while a
# native Roster role popup opened). roster-popup-stress opens/closes every role popup 56 times per run.
# (case, count, step limit seconds); the limit also bounds the repeat inside the parallel Linux phase.
# Run 44305798609: each fresh tour-09 took ~112-116 s plus launch, so nine needed more than the
# former 900 s bound; 1,800 s holds nine with headroom inside the 330-minute workstation job.
LINUX_REPEATS=(('roster-popup-stress',3,600),('tour-09',9,1800))
# Run 44199687411: 25 tours took ~3240 s on the RTX 2080 SUPER and menu-preview was
# still progressing when the 3600 s bound expired; water-surface had not started.
LINUX_GRAPHICAL_SUITE_BUDGET_SECONDS=7200
# Since 2026-11-29 Windows runs the same complete suite on the same GPU model (the workstation VM's
# passed-through RTX 2080 SUPER), with no paid campaign window, so it gets the Linux budget. The
# step headroom check below still needs E-now >= 20 min + this budget before the suite starts.
WINDOWS_GRAPHICAL_SUITE_BUDGET_SECONDS=LINUX_GRAPHICAL_SUITE_BUDGET_SECONDS
# Linux runs its remaining phase as parallel workers on the one host GPU, each with its own Xvfb display,
# PulseAudio sink, owned server and TMPDIR (AppImage extraction). The graphical cases go through one
# claim queue, so every case runs exactly once in a fresh process; the first worker runs the saved startups,
# package replay and diagnostic repeats before joining the queue. Run 46296107981 spent 114.5 min doing all
# of this serially (tours 87 min, repeats 24.5 min) while the host GPU stayed mostly idle.
LINUX_WORKERS=int(os.environ.get('BLAST_GPU_LINUX_WORKERS')or 3)
# Worker N starts N*stagger seconds after the first. A same-instant start (three AppImage extractions, servers
# and cold pipeline compiles at once) failed the in-game 20 s graphics-preparation check on the workstation.
LINUX_WORKER_STAGGER_SECONDS=90
# Default physical adapter fragment; both workstation lanes also set EXPECTED_ADAPTER explicitly.
WORKSTATION_ADAPTER='RTX 2080 SUPER'

OTHER_STAGES=('sunken-temple','rock-garden','top-rules','blizzard-battle','greedy-trap','field-of-grass','in-the-gutter','sea-sick','lost-at-sea','circuit-garden')

def high_driver_qualifies(target,driver):
    """Only the shipping Windows Vulkan path qualifies; D3D12 remains diagnostic evidence."""
    return target in ('windows-x64','linux-x64')and driver=='vulkan'

def record_high_verdict(target,driver,high,technical,diagnostics):
    if len(high['runs'])!=2 or any(r['exitCode']or r['validationErrors']or r['runtimeErrors']for r in high['runs']):
        raise RuntimeError('Original High capture execution failed; raw repeat verdict is separate')
    if high_driver_qualifies(target,driver):technical.append(high['passed'])
    elif target=='windows-x64'and driver=='d3d12':diagnostics.append({'driver':driver,'scope':'diagnostic-only','passed':high['passed'],'errors':high.get('errors',[])})
    else:raise RuntimeError('Unexpected GPU target/driver classification: '+target+'/'+driver)

def collect_stage_captures(directory,output,target,revision,provenance,expiry,driver='vulkan',expected_adapter=WORKSTATION_ADAPTER,processes=2):
    """Retain the other six original-High scenes; core owns Up & Down's effect controls."""
    output.mkdir(exist_ok=False)
    if processes not in (1,2):raise ValueError('Stage collection supports one or two explicitly recorded processes')
    report={'source':revision,'driver':driver,'expectedAdapter':expected_adapter,'processesPerStage':processes,'freshProcessCoverage':processes==2,'scope':'Original High all-stage images and strict repeats; cross-GPU/effect review remains separate',
            'collectionComplete':False,'repeatsExact':False,'runs':[],'comparisons':[],'errors':[]}
    executable=None
    try:
        if expiry-time.time()<23*60:raise RuntimeError('Insufficient fixed-lifetime stage-capture headroom')
        executable=crossplay_runtime.install(directory,target,output)
        for stage in OTHER_STAGES:
            for index in range(processes):
                if expiry-time.time()<23*60:raise RuntimeError('Stage collection partial at fixed cleanup boundary')
                case=output/stage/f'run-{index}';case.mkdir(parents=True)
                command=[str(executable),*visual_parity.renderer_arguments(target,driver),'--windowed','--max-fps','30','--fixed-fps','30','--disable-vsync','--',
                         '--display-windowed','--playtest=visual-parity','--playtest-output='+str(case),'--parity-stage='+stage,
                         '--parity-provenance='+str(provenance),'--diagnose-error-threads']
                row={'stage':stage,'index':index,'command':command,'launchPath':'ordinary-launcher-default'if target=='windows-x64'and driver=='vulkan'else'explicit-api','passed':False};report['runs'].append(row)
                with (case/'runtime.log').open('w')as log:
                    result=subprocess.run(command,cwd=case,stdout=log,stderr=subprocess.STDOUT,timeout=180)
                summary=json.loads((case/'summary.json').read_text());text=(case/'runtime.log').read_text(errors='replace')
                errors=crossplay_runtime.validate_summary(summary,case,'visual-parity',False)
                device=json.loads((case/'visual-parity-observations.json').read_text())
                runtime_errors=[s for s in text.splitlines()if re.search(r'(^|\s)(ERROR:|SCRIPT ERROR:|Unhandled exception|FATAL:)',s)]
                attribution=case/'error-threads.json'
                # Observer only: runtime errors below remain fatal whatever the attribution says.
                row['errorThreads']=json.loads(attribution.read_text())['errors']if attribution.is_file()else None
                row.update(exitCode=result.returncode,assertions=summary.get('assertions'),device=device,validationErrors=errors,
                           runtimeErrors=runtime_errors,runtimeWarnings=[s for s in text.splitlines()if 'WARNING:'in s])
                row['passed']=not(result.returncode or errors or runtime_errors)and summary['release']['revision']==revision and device['driver']==driver and visual_parity.hardware_adapter_matches(device,expected_adapter)
                if not row['passed']:raise RuntimeError('Stage capture execution/device failed: '+stage)
                for name,right in [('same-draw','parity-base-a-1.png'),('fresh-target','parity-base-b-0.png')]:
                    _,code=visual_parity.pair(case/'parity-base-a-0.png',case/right,case/name)
                    report['comparisons'].append({'stage':stage,'index':index,'name':name,'exitCode':code})
            if processes==2:
                _,code=visual_parity.pair(output/stage/'run-0/parity-base-a-0.png',output/stage/'run-1/parity-base-a-0.png',output/stage/'fresh-process')
                report['comparisons'].append({'stage':stage,'name':'fresh-process','exitCode':code})
        report['collectionComplete']=True
        report['repeatsExact']=all(row['exitCode']==0 for row in report['comparisons'])
    except (OSError,ValueError,RuntimeError,KeyError,TypeError,subprocess.SubprocessError)as error:report['errors'].append(str(error))
    finally:
        if target=='windows-x64'and executable is not None and(executable.parent/'unins000.exe').is_file():
            try:subprocess.run([str(executable.parent/'unins000.exe'),'/VERYSILENT','/SUPPRESSMSGBOXES','/NORESTART'],check=True,timeout=120)
            except subprocess.SubprocessError as error:report['collectionComplete']=False;report['errors'].append('Owned uninstall failed: '+str(error))
        (output/'stage-captures.json').write_text(json.dumps(report,indent=2)+'\n')
    return report

def run_linux_workers(output,step_record,limit,expiry):
    """Linux remaining phase: LINUX_WORKERS concurrent workers; returns once all have stopped."""
    import threading
    if not 1<=LINUX_WORKERS<=6:raise ValueError('BLAST_GPU_LINUX_WORKERS must be 1-6')
    if expiry-time.time()<20*60+limit:raise RuntimeError('Insufficient fixed-lifetime headroom for parallel Linux remaining phase')
    desktop=[sys.executable,'tools/packaging/linux-desktop.py','--']
    verify=[sys.executable,'tools/packaging/verify-desktop.py','--target','linux-x64','--graphical','--disposable-desktop']
    shard = step_record.get('linuxShard')
    restriction = ['--linux-shard', shard] if shard else []
    queue=output/'graphical-claims'
    deadline=time.monotonic()+limit
    plans=[]
    for index in range(LINUX_WORKERS):
        commands=[]
        if index==0 and shard != 'burbi-box':
            commands+=[('actual-package-replay',[sys.executable,'tools/ci/authority_replay.py','run','--target','linux-x64','--expected-revision',step_record['source'],'--output',str(output/'replay')],300),
                       ('saved-startups',[*desktop,sys.executable,'tools/packaging/startup-desktop.py','--target','linux-x64'],600)]
            # Fresh-process repeats with crash capture. Diagnostic: they cannot qualify anything, and any
            # crash or failure makes the step, and therefore the target, fail.
            commands+=[('repeat-'+case,[*desktop,*verify,'--repeat',case+':'+str(count)],bound)for case,count,bound in LINUX_REPEATS]
        part = (shard + '-' if shard else '') + 'w' + str(index+1)
        commands.append(('graphical-worker-'+str(index+1),[*desktop,*verify,*restriction,'--claim-dir',str(queue),'--part',part],limit))
        plans.append(commands)
    def work(index,commands):
        time.sleep(index*LINUX_WORKER_STAGGER_SECONDS)
        # Outside artifacts/: extracted AppImages must never reach the uploaded diagnostics.
        environment=dict(os.environ,TMPDIR=tempfile.mkdtemp(prefix='blast-linux-w'+str(index+1)+'-'))
        for name,command,bound in commands:
            record={'name':name,'worker':index+1,'command':command,'completed':False};step_record['steps'].append(record)
            start=time.monotonic();allowed=max(1,min(bound,deadline-start))
            try:
                with (output/(name+'.log')).open('w')as log:
                    result=subprocess.run(command,cwd=ROOT,stdout=log,stderr=subprocess.STDOUT,env=environment,timeout=allowed)
                record.update(exitCode=result.returncode,completed=True)
            except subprocess.TimeoutExpired:
                record.update(exitCode=124,error=f'{name} exceeded its {round(allowed)} s bound')
            record['seconds']=round(time.monotonic()-start,3)
    threads=[threading.Thread(target=work,args=(index,commands))for index,commands in enumerate(plans)]
    for thread in threads:thread.start()
    for thread in threads:thread.join()


def run(args):
    target=args.target;output=ROOT/'artifacts'/('gpu-campaign-'+target+'-'+args.phase);output.mkdir(exist_ok=False)
    expiry=datetime.datetime.fromisoformat(args.expiry.replace('Z','+00:00')).timestamp()
    report={'scope':'Authorized diagnostic collection, not release approval','passed':False,'collectionComplete':False,
            'source':args.expected_revision,'target':target,'phase':args.phase,'os':platform.platform(),
            'runnerSource':subprocess.check_output(['git','rev-parse','HEAD'],text=True).strip(),
            'expiryUtc':args.expiry,'steps':[],'errors':[]}
    shard = os.environ.get('BLAST_LINUX_SHARD') if target == 'linux-x64' else None
    if shard:
        report.update(linuxShard=shard, qualificationRunId=os.environ['GITHUB_RUN_ID'],
                      verificationRunId=os.environ['VERIFICATION_RUN'])
    def step(name,command,limit,diagnostic=False):
        if expiry-time.time()<20*60+limit:raise RuntimeError('Insufficient fixed-lifetime headroom for '+name)
        record={'name':name,'command':command,'completed':False};report['steps'].append(record);start=time.monotonic()
        with (output/(name+'.log')).open('w')as log:
            result=subprocess.run(command,cwd=ROOT,stdout=log,stderr=subprocess.STDOUT,timeout=limit)
        record.update(exitCode=result.returncode,seconds=round(time.monotonic()-start,3),completed=True)
        if result.returncode and not diagnostic:raise RuntimeError('Failed execution phase '+name)
        return result.returncode
    try:
        data=crossplay_runtime.metadata(ROOT/'artifacts',target)
        if data['revision']!=args.expected_revision:raise ValueError('Wrong frozen source')
        report['download']=download_formats.inspect(ROOT/'artifacts',target,data['revision'],data['release'])
        if args.phase=='core':
            report['capabilityPassed']=False
            drivers=['vulkan','d3d12']if target=='windows-x64'else['vulkan']
            for driver in drivers:
                depth=output/('depth-'+driver)
                step('small-resource-'+driver,[sys.executable,'tools/qa/depth_probe.py','--godot',str(args.godot),'--driver',driver,'--output',str(depth)],180)
                result=json.loads((depth/'depth-probe.json').read_text());original=next(c for c in result['cases']if c['name']=='msaa-2x')
                device=original['metadata']['device'];report.setdefault('devices',[]).append(original['metadata'])
                if args.expected_adapter.casefold()not in device.casefold()or any(x in device.lower()for x in ('warp','basic render','llvmpipe','lavapipe','swiftshader')):
                    raise ValueError('Capability failed: selected hardware '+args.expected_adapter+' is absent')
                for plane in original['planeCenters']:
                    if any(abs(plane[key]-plane['expectedReverseOrthoDepth'])>1e-6 for key in ('rawSample0','rawSample1','resolved')):
                        raise ValueError('Capability failed: original2x known-plane depth is invalid')
                clears=next(c for c in result['cases']if c['name']=='msaa-2x-clear-attachments')['customClears']
                for item in clears.values():
                    for key in ('minimumRaw0Raw1Resolved','maximumRaw0Raw1Resolved'):
                        if item['bufferSummary'][key][:2]!=[.75,.75]:raise ValueError('Capability failed: original2x sample clear is invalid')
            report['capabilityPassed']=True
            if target=='windows-x64':
                health=[]
                for driver in drivers:
                    destination=output/('health-'+driver)
                    command=[sys.executable,'tools/ci/gpu_health.py','--expected-revision',args.expected_revision,'--driver',driver,'--output',str(destination)]
                    if driver=='vulkan':command+=['--default-driver']
                    step('game-health-'+driver,command,240)
                    health.append(json.loads((destination/'gpu-health.json').read_text()))
                # D3D12 and Vulkan both name the adapter ('NVIDIA GeForce RTX 2080 SUPER'). Both game receipts
                # are bound to this VM's one passed-through GPU and executable.
                if any(args.expected_adapter.casefold()not in row['health']['adapter'].casefold()for row in health):raise ValueError('Windows API control did not use the selected '+args.expected_adapter)
                report['actualGameHealth']=health
            technical=[];report['diagnosticControls']=[]
            for driver in drivers:
                destination=output/('high-'+driver)
                command=[sys.executable,'tools/ci/visual_parity.py','--target',target,'--expected-revision',args.expected_revision,'--expected-adapter',args.expected_adapter,'--output',str(destination)]
                if target=='windows-x64'and driver=='d3d12':command+=['--diagnostic-windows-driver',driver]
                step('original-high-'+driver,command,900,diagnostic=True)
                high=json.loads((destination/'visual-parity-native.json').read_text())
                record_high_verdict(target,driver,high,technical,report['diagnosticControls'])
            if not technical:raise RuntimeError('No qualifying High renderer verdict was collected')
            stages=collect_stage_captures(ROOT/'artifacts',output/'all-stages',target,args.expected_revision,
                                          output/'high-vulkan/provenance.json',expiry,expected_adapter=args.expected_adapter)
            report['allStages']=stages
            if not stages['collectionComplete']:raise RuntimeError('All-stage captures are incomplete; retain partial evidence')
            technical.append(stages['repeatsExact'])
            report['collectionComplete']=True;report['passed']=all(technical)
            report['technicalVerdict']='pass'if report['passed']else'failed strict repeat/control; complete raw captures retained'
            files=[{'path':str(p.relative_to(output)),'sha256':hashlib.sha256(p.read_bytes()).hexdigest()}for p in sorted(output.rglob('*'))if p.is_file()and p.suffix in('.png','.json','.bin','.gz','.log')]
            (output/'core-capture-files.json').write_text(json.dumps({'source':args.expected_revision,'files':files},indent=2)+'\n')
        else:
            if target=='windows-x64' and not args.skip_bisection:
                for control in ('ssil','ssao','glow','shadows','msaa'):
                    step('bisect-'+control,[sys.executable,'tools/ci/frozen_effect_control.py','--target',target,'--expected-revision',args.expected_revision,'--driver','d3d12','--control',control,'--output',str(output/('bisect-'+control))],600,diagnostic=True)
            if target=='windows-x64' and args.skip_bisection:
                report['bisectionNotRunReason']='User-directed: Vulkan repeats exactly; use remaining time for tours, no product API change'
            if target=='linux-x64':
                report['linuxWorkers']=LINUX_WORKERS
                try:run_linux_workers(output,report,LINUX_GRAPHICAL_SUITE_BUDGET_SECONDS,expiry)
                finally:
                    report['diagnosticRepeats']={}
                    for case,_,_ in (() if shard == 'burbi-box' else LINUX_REPEATS):
                        receipt=ROOT/'artifacts'/('Blast-Circuit-linux-x64-repeat-'+case+'.json')
                        report['diagnosticRepeats'][case]=json.loads(receipt.read_text())if receipt.is_file()else{'error':'repeat receipt missing'}
                # Split campaigns join both queues in the hosted finalizer.
                if not shard:
                    step('merge-native-graphical',[sys.executable,'tools/packaging/verify-desktop.py','--target',target,'--graphical','--merge'],300,diagnostic=True)
            else:
                step('actual-package-replay',[sys.executable,'tools/ci/authority_replay.py','run','--target',target,'--expected-revision',args.expected_revision,'--output',str(output/'replay')],300,diagnostic=True)
                # Tours are last. A headroom failure is explicit partial coverage, never a pass.
                # verify-desktop bounds each scenario process separately; the previous
                # 1,800s campaign wrapper expired while later tours still had to run.
                step('complete-native-graphical',[sys.executable,'tools/packaging/verify-desktop.py','--target',target,'--graphical','--disposable-desktop','--default-renderer'],WINDOWS_GRAPHICAL_SUITE_BUDGET_SECONDS,diagnostic=True)
            report['collectionComplete']=True;report['passed']=all(r['exitCode']==0 for r in report['steps'])
    except (OSError,ValueError,KeyError,RuntimeError,subprocess.SubprocessError)as error:report['errors'].append(str(error))
    finally:(output/'campaign-result.json').write_text(json.dumps(report,indent=2)+'\n')
    print(json.dumps({'target':target,'phase':args.phase,'collectionComplete':report['collectionComplete'],'technicalPassed':report['passed'],'errors':report['errors']}))
    # Core collection also records raw all-stage variance. Both host modes
    # validate the original High controls separately in gpu_release_gates.
    if shard and args.phase == 'remaining' and not report['passed']:
        return 1
    return 0 if report['collectionComplete'] else 1

if __name__=='__main__':
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--target',choices=('windows-x64','linux-x64'),required=True)
    parser.add_argument('--expected-revision',required=True);parser.add_argument('--expiry',required=True);parser.add_argument('--godot',type=Path,required=True)
    parser.add_argument('--phase',choices=('core','remaining'),required=True)
    parser.add_argument('--skip-bisection',action='store_true')
    parser.add_argument('--expected-adapter',default=os.environ.get('EXPECTED_ADAPTER')or WORKSTATION_ADAPTER,
                        help='Physical adapter name fragment every device check must match (workstation: RTX 2080 SUPER)')
    raise SystemExit(run(parser.parse_args()))
