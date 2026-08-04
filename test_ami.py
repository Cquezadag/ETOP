import socket
import time

s = socket.socket()
s.connect(("192.168.10.15", 5038))
print(s.recv(1024).decode())

# Login
login = "Action: Login\r\nUsername: admin\r\nSecret: admin\r\n\r\n"
s.send(login.encode())
time.sleep(0.5)
print(s.recv(2048).decode())

# Originate
originate = "Action: Originate\r\nChannel: PJSIP/addpac_isatdock\r\nExten: 1003\r\nContext: from-internal\r\nPriority: 1\r\nCallerId: etop\r\nVariable: EXTEN=1003\r\nAsync: true\r\n\r\n"
s.send(originate.encode())
time.sleep(2)
print(s.recv(4096).decode())
s.close()
