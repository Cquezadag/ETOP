import socket
import time

s = socket.socket()
s.connect(("192.168.10.15", 5038))
print(s.recv(1024).decode())

login = "Action: Login\r\nUsername: admin\r\nSecret: admin\r\n\r\n"
s.send(login.encode())
time.sleep(0.5)
print(s.recv(2048).decode())

# Test direct Local channel originate with number
originate = "Action: Originate\r\nChannel: Local/900870776999999@from-internal/n\r\nApplication: Wait\r\nData: 3600\r\nCallerId: \"1003\" <1003>\r\nAsync: true\r\n\r\n"
s.send(originate.encode())
time.sleep(5)
resp = s.recv(8192).decode()
print(resp)
s.close()
