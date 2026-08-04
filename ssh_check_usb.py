import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        commands = [
            "lsusb",
            "ls -la /dev/ttyUSB* /dev/ttyACM* 2>/dev/null",
            "dmesg | grep -i tty | tail -n 20",
            # Loop through all ttyUSB devices and get their udev info
            "for sysdevpath in $(find /sys/bus/usb/devices/usb*/ -name dev); do ( syspath=\"${sysdevpath%/dev}\"; devname=\"$(udevadm info -q name -p $syspath)\"; [[ \"$devname\" == \"bus/\"* ]] && exit; eval \"$(udevadm info -q property --export -p $syspath)\"; [[ -z \"$ID_SERIAL\" ]] && exit; echo \"/dev/$devname - $ID_SERIAL\"; ) done"
        ]
        
        for cmd in commands:
            print(f"--- Running: {cmd} ---")
            stdin, stdout, stderr = client.exec_command(cmd)
            print(stdout.read().decode('utf-8'))
            err = stderr.read().decode('utf-8')
            if err:
                print("ERR: ", err)
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
