import urllib.request
import json

req = urllib.request.Request("http://192.168.10.119:5000/api/auth/login", data=json.dumps({"email":"admin@etop.local","password":"Admin123!"}).encode(), headers={"Content-Type": "application/json"})
resp = urllib.request.urlopen(req)
token = json.loads(resp.read().decode())["accessToken"]

dev_id = "f0d39080-b1e8-4399-ba46-e5c70adb5d5a"

req2 = urllib.request.Request(f"http://192.168.10.119:5000/api/recordings/device/{dev_id}", headers={"Authorization": "Bearer " + token})
resp2 = urllib.request.urlopen(req2)
recordings = json.loads(resp2.read().decode())

# Sort by startedAt desc
recordings.sort(key=lambda r: r["startedAt"], reverse=True)

print(f"Total recordings: {len(recordings)}")
print("\\n=== Last 3 recordings ===")
for r in recordings[:3]:
    print(json.dumps(r, indent=2))
