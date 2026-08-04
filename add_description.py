import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            'docker exec etop-postgres psql -U postgres -d etop -c "ALTER TABLE devices.\\"Devices\\" ADD COLUMN \\"Description\\" varchar(1000) DEFAULT \'\';"',
            'docker exec etop-postgres psql -U postgres -d etop -c "ALTER TABLE devices.\\"DeviceGroups\\" ADD COLUMN \\"Description\\" varchar(500) DEFAULT \'\';"',
            'docker exec etop-postgres psql -U postgres -d etop -c "ALTER TABLE devices.\\"DeviceTypes\\" ADD COLUMN \\"Description\\" varchar(500) DEFAULT \'\';"',
            'docker exec etop-postgres psql -U postgres -d etop -c "ALTER TABLE rules.\\"AlertRules\\" ADD COLUMN \\"Description\\" varchar(1000) DEFAULT \'\';"',
            'docker exec etop-postgres psql -U postgres -d etop -c "ALTER TABLE ops.\\"Incidents\\" ADD COLUMN \\"Description\\" varchar(1000) DEFAULT \'\';"',
            'docker exec etop-postgres psql -U postgres -d etop -c "ALTER TABLE scheduling.\\"ScheduledCalls\\" ADD COLUMN \\"Description\\" varchar(1000) DEFAULT \'\';"',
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
