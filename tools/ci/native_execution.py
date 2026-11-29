"""Explicit disposable execution provenance: native evidence runs only inside a GitHub Actions job.

Hosted native runners and the owned workstation's single-use JIT runners (Linux container and
Windows VM) are both Actions jobs; the runner name identifies which one ran the evidence.
"""
import json
import os


def context(revision,target,root):
    if os.environ.get('GITHUB_ACTIONS')=='true':
        result={'kind':'github-actions'}
        for key,name in (('runnerName','RUNNER_NAME'),('runId','GITHUB_RUN_ID'),('job','GITHUB_JOB')):
            if os.environ.get(name):result[key]=os.environ[name]
        return result
    raise RuntimeError('Use an explicit disposable native CI execution context')


if __name__=='__main__':
    import argparse
    from pathlib import Path
    parser=argparse.ArgumentParser(description=__doc__);parser.add_argument('--revision',required=True)
    parser.add_argument('--target',required=True)
    args=parser.parse_args();print(json.dumps(context(args.revision,args.target,Path(__file__).resolve().parents[2])))
