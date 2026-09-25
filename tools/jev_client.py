#!/usr/bin/env python3
# jev_client.py — 通过外部代理接口控制运行中的席位。
# 学习与使用：先读 request 再读 main；需要游戏中的代理服务，候选由服务端提供。
# 工具导航、依赖与副作用分类：tools/README.md；参与开发：CONTRIBUTING.md。

"""Control a running external-agent seat with TypeSafe Jev (standard library only)."""
import argparse
import json
import os
import time
import urllib.error
import urllib.request
import uuid


def request(url, token, payload=None):
    body = None if payload is None else json.dumps(payload).encode()
    req = urllib.request.Request(url, data=body, headers={
        'Authorization': 'Bearer ' + token, 'Content-Type': 'application/json'})
    with urllib.request.urlopen(req, timeout=8) as response:
        return json.load(response)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--url', default='http://127.0.0.1:18771')
    parser.add_argument('--calls', type=int, default=120, help='Maximum paid model calls')
    parser.add_argument("--interval", type=float, default=.2, help="Seconds between request starts (minimum 0.1)")
    args = parser.parse_args()
    if not .1 <= args.interval <= 2:
        parser.error("Interval must be between 0.1 and 2 seconds")
    args.url = args.url.rstrip('/')
    if args.url != 'http://127.0.0.1:18771':
        parser.error('Use the game loopback endpoint http://127.0.0.1:18771')
    token, key = os.environ.get('RA7_AGENT_TOKEN'), os.environ.get('JEV_API_KEY')
    if not token or not key:
        parser.error('Set RA7_AGENT_TOKEN from Copy API connection, and JEV_API_KEY')
    calls = min(2000, max(1, args.calls))
    for _ in range(calls):
        started = time.monotonic()
        try:
            packet = request(args.url + '/v1/candidates', token)
            if not packet['Observation']['active']:
                print('Match ended')
                break
            questions = {}
            for channel in ('economy', 'production', 'workers', 'tactics'):
                candidates = [c for c in packet['Candidates'] if c['Channel'] == channel]
                if len(candidates) > 1:
                    questions[channel] = {'type': 'choice', 'instructions':
                        'Win this RTS match. Build power, refinery, barracks and a balanced army. '
                        'Assign harvesters and defend raids. Preserve ongoing attacks. '
                        'Choose one legal action; other channels decide independently.',
                        'criteria': {c['Id']: c['Label'] for c in candidates}}
            if not questions:
                time.sleep(args.interval)
                continue
            answer = request('https://api.typesafe.ai/v1/systemone', key, {
                'model': 'jev-1.13.0', 'state': packet['Observation'], 'questions': questions})
            choices = [answer['answers'][q]['choice'] for q in questions
                       if answer['answers'][q]['confidence'] >= .15]
            # Keep this request id for a retry after a transport timeout. Never regenerate
            # it to retry the same decision: the server uses it to prevent double spending.
            action = {'RequestId': uuid.uuid4().hex, 'Snapshot': packet['Snapshot'], 'Choices': choices}
            try:
                receipt = request(args.url + '/v1/actions', token, action)
            except (TimeoutError, urllib.error.URLError):
                receipt = request(args.url + '/v1/actions', token, action)
            print(json.dumps({'model': answer['model'], 'results': receipt['Results']}), flush=True)
        except (urllib.error.URLError, TimeoutError, KeyError, ValueError):
            print('Request failed or returned an invalid response; stopping. No credentials logged.')
            return 1
        time.sleep(max(0, args.interval - (time.monotonic() - started)))
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
