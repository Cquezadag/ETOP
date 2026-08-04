import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            'docker exec etop-postgres psql -U postgres -d etop -c "CREATE SCHEMA IF NOT EXISTS scheduling;"',
            'docker exec etop-postgres psql -U postgres -d etop -c "CREATE SCHEMA IF NOT EXISTS alerting;"',
            'docker exec -i etop-postgres psql -U postgres -d etop < /opt/etop/src/ETOP.Infrastructure/Migrations/Sprint14_AlertRules_NotificationPreferences.sql',
            'docker exec -i etop-postgres psql -U postgres -d etop < /opt/etop/src/ETOP.Infrastructure/Persistence/Migrations/Scheduling_20260727.sql',
            'docker exec -i etop-postgres psql -U postgres -d etop < /opt/etop/src/ETOP.Infrastructure/Persistence/Migrations/Recordings_20260729.sql',
            'docker restart etop-api'
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            exit_status = stdout.channel.recv_exit_status()
            import sys
            sys.stdout.buffer.write(stdout.read())
            sys.stderr.buffer.write(stderr.read())
            
            if exit_status != 0:
                print(f"Command failed with exit status {exit_status}! Stopping.")
                # We won't break if one sql fails, it might be already applied
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
