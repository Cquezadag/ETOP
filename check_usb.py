import paramiko, sys

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
    try:
        # Check USB devices and ttyACM ports on the Proxmox host (or LXC)
        cmd = 'lsusb; echo "---"; ls -l /dev/ttyACM*; echo "---"; ls -l /dev/ttyUSB*'
        stdin, stdout, stderr = client.exec_command(cmd)
        print("=== USB PORTS ===")
        print(stdout.read().decode('utf-8', errors='replace'))
        err = stderr.read().decode('utf-8', errors='replace')
        if err:
            print("=== ERRORS ===")
            print(err)
            
        # Check what is inside the docker container
        cmd = 'docker exec etop-api ls -l /dev/ttyACM* /dev/ttyUSB*'
        stdin, stdout, stderr = client.exec_command(cmd)
        print("=== DOCKER PORTS ===")
        print(stdout.read().decode('utf-8', errors='replace'))
    finally:
        client.close()

if __name__ == '__main__':
    run()
