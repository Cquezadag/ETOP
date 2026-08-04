import urllib.request
import urllib.parse
import json

req = urllib.request.Request('http://192.168.10.119:5000/api/auth/login', data=json.dumps({'email':'admin@etop.local','password':'Admin123!'}).encode(), headers={'Content-Type': 'application/json'})
resp = urllib.request.urlopen(req)
token = json.loads(resp.read().decode())['accessToken']

req_dev = urllib.request.Request('http://192.168.10.119:5000/api/devices', headers={'Authorization': 'Bearer ' + token})
resp_dev = urllib.request.urlopen(req_dev)
devices = json.loads(resp_dev.read().decode())
dev_id = devices[0]['id']

req2 = urllib.request.Request(f'http://192.168.10.119:5000/api/recordings/device/{dev_id}', headers={'Authorization': 'Bearer ' + token})
resp2 = urllib.request.urlopen(req2)
recordings = json.loads(resp2.read().decode())

if not recordings:
    print('No recordings found')
else:
    rec_id = recordings[0]['id']
    print(f'Fetching audio for recording {rec_id}')
    try:
        req3 = urllib.request.Request(f'http://192.168.10.119:5000/api/recordings/{rec_id}/audio/{token}')
        resp3 = urllib.request.urlopen(req3)
        print(f'Status: {resp3.status}')
        print(f'Headers: {resp3.headers}')
        print(f'Body start: {resp3.read()[:50]}')
    except Exception as e:
        print(f'Error fetching audio: {e}')
        if hasattr(e, "read"):
            print(f'Error body: {e.read().decode()}')
