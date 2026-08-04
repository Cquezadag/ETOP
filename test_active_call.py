import urllib.request
import json

req = urllib.request.Request("http://192.168.10.119:5000/api/auth/login", data=json.dumps({"email":"admin@etop.local","password":"Admin123!"}).encode(), headers={"Content-Type": "application/json"})
resp = urllib.request.urlopen(req)
token = json.loads(resp.read().decode())["accessToken"]

dev_id = "f0d39080-b1e8-4399-ba46-e5c70adb5d5a"

req3 = urllib.request.Request(f"http://192.168.10.119:5000/api/devices/{dev_id}/active-call", headers={"Authorization": "Bearer " + token})
try:
    resp3 = urllib.request.urlopen(req3)
    print("Active call:", resp3.read().decode())
except Exception as e:
    print("Error:", e)
    if hasattr(e, "read"):
        print("Body:", e.read().decode()[:500])
