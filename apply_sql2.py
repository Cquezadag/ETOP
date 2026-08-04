import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            'docker exec etop-postgres psql -U postgres -d etop -c "CREATE SCHEMA IF NOT EXISTS rules;"',
            'docker exec etop-postgres psql -U postgres -d etop -c "CREATE SCHEMA IF NOT EXISTS notifications;"',
            'docker exec -i etop-postgres psql -U postgres -d etop < /opt/etop/src/ETOP.Infrastructure/Migrations/Sprint14_AlertRules_NotificationPreferences.sql',
            'docker restart etop-api'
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
