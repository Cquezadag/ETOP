import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        cmd = 'docker exec etop-postgres psql -U postgres -d etop -c "SELECT table_schema, table_name FROM information_schema.tables WHERE table_schema NOT IN (\'pg_catalog\', \'information_schema\');"'
        print(f"--- Running: {cmd} ---")
        stdin, stdout, stderr = client.exec_command(cmd)
        
        import sys
        sys.stdout.buffer.write(stdout.read())
        sys.stderr.buffer.write(stderr.read())
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
