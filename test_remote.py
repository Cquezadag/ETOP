import paramiko
import sys

script = '''
import urllib.request
import json
req = urllib.request.Request("http://localhost:5000/api/auth/login", data=json.dumps({"email": "admin@etop.local", "password": "admin"}).encode('utf-8'), headers={'Content-Type': 'application/json'})
try:
    with urllib.request.urlopen(req) as resp:
        token = json.loads(resp.read().decode())["token"]
except Exception as e:
    print("Login failed:", e)
    exit(1)

req = urllib.request.Request("http://localhost:5000/api/recordings", headers={"Authorization": f"Bearer {token}"})
try:
    with urllib.request.urlopen(req) as resp:
        recordings = json.loads(resp.read().decode())
    if not recordings:
        print("No recordings found.")
        exit(0)
    
    rec = recordings[0]
    rec_id = rec["id"]
    print(f"Format: {rec.get('format')}, Path: {rec.get('recordingPath')}")
    
    audio_url = f"http://localhost:5000/api/recordings/{rec_id}/audio?token={token}"
    print(f"Requesting: {audio_url}")
    
    req_audio = urllib.request.Request(audio_url, headers={"Range": "bytes=0-"})
    with urllib.request.urlopen(req_audio) as audio_resp:
        print(f"Status Code: {audio_resp.getcode()}")
        print(f"Headers: {audio_resp.headers}")
except Exception as e:
    print("Error:", e)
    if hasattr(e, 'read'):
        print(e.read().decode())
'''

client = paramiko.SSHClient()
client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
client.connect('192.168.10.119', username='root', password='T3lr3ds4t2026..')
stdin, stdout, stderr = client.exec_command('python3 -c "' + script + '"')
print(stdout.read().decode())
print(stderr.read().decode())
