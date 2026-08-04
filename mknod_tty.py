import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "mknod /dev/ttyUSB0 c 188 0",
            "chmod 666 /dev/ttyUSB0",
            "ls -ld /dev/ttyUSB*",
            "docker restart etop-api"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            import sys
            sys.stdout.buffer.write(stdout.read())
            sys.stderr.buffer.write(stderr.read())
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
