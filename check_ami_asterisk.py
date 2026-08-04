import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        # Connect to Asterisk Server
        client.connect('192.168.10.15', username='root', password='T3lr3ds4t')
        
        commands = [
            "asterisk -rx 'manager show connected'",
            "asterisk -rx 'sip show peers' | grep -i addpac",
            "asterisk -rx 'pjsip show endpoints' | grep -i addpac"
        ]
        
        for cmd in commands:
            print(f"--- Asterisk Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            import sys
            sys.stdout.buffer.write(stdout.read())
            sys.stderr.buffer.write(stderr.read())
            
    except Exception as e:
        print(f"Asterisk SSH Error: {e}")
    finally:
        client.close()

if __name__ == '__main__':
    run()
