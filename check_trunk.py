import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.15', username='root', password='T3lr3ds4t')
        
        commands = [
            "cat /etc/asterisk/pjsip.conf | grep -A 20 -B 2 addpac",
            "cat /etc/asterisk/pjsip.endpoint.conf | grep -A 20 -B 2 addpac",
            "cat /etc/asterisk/pjsip_custom.conf | grep -A 20 -B 2 addpac",
            "cat /etc/asterisk/sip.conf | grep -A 20 -B 2 addpac",
            "asterisk -rx 'pjsip show endpoint addpac_isatdock'"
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
