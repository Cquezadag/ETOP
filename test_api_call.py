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

# Initiate call (ATD command with number)
body = json.dumps({"commandType": "ATD", "parameters": {"number": "+870776999999"}}).encode()
req3 = urllib.request.Request(f"http://192.168.10.119:5000/api/devices/{dev_id}/commands", data=body, headers={"Authorization": "Bearer " + token, "Content-Type": "application/json"})
try:
    resp3 = urllib.request.urlopen(req3)
    print("Call result:", resp3.read().decode()[:500])
except Exception as e:
    print("Error calling:", e)
    if hasattr(e, "read"):
        print("Error body:", e.read().decode()[:500])
