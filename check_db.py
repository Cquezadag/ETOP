import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "docker exec etop-postgres psql -U postgres -d etop -c \"SELECT id, \\\"Name\\\", \\\"TenantId\\\" FROM \\\"Devices\\\" WHERE id = 'f0d39080-b1e8-4399-ba46-e5c70adb5d5a';\"",
            "docker exec etop-postgres psql -U postgres -d etop -c \"SELECT id, \\\"Name\\\" FROM \\\"Tenants\\\";\""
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
