import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        print("Connecting to Asterisk server...")
        client.connect('192.168.10.15', username='root', password='T3lr3ds4t')
        
        commands = [
            "ls -la /var/spool/asterisk/monitor/"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            import sys
            sys.stdout.buffer.write(stdout.read())
            sys.stderr.buffer.write(stderr.read())
            
    except Exception as e:
        print(f"Failed to connect: {e}")
    finally:
        client.close()

if __name__ == '__main__':
    run()
