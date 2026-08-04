import urllib.request
import json

req = urllib.request.Request("http://192.168.10.119:5000/api/auth/login", data=json.dumps({"email":"admin@etop.local","password":"Admin123!"}).encode(), headers={"Content-Type": "application/json"})
resp = urllib.request.urlopen(req)
token = json.loads(resp.read().decode())["accessToken"]

# Get devices
req2 = urllib.request.Request("http://192.168.10.119:5000/api/devices", headers={"Authorization": "Bearer " + token})
resp2 = urllib.request.urlopen(req2)
devices = json.loads(resp2.read().decode())
dev_id = devices[0]["id"]
print("Device ID:", dev_id, "Name:", devices[0]["deviceName"])

# Check call status
req3 = urllib.request.Request(f"http://192.168.10.119:5000/api/devices/{dev_id}/call/status", headers={"Authorization": "Bearer " + token})
try:
    resp3 = urllib.request.urlopen(req3)
    print("Call status:", resp3.read().decode())
except Exception as e:
    print("Error getting call status:", e)
    if hasattr(e, "read"):
        print("Error body:", e.read().decode()[:500])
