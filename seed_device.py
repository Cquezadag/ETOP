import paramiko

def run():
    client = paramiko.SSHClient()
    client.set_missing_host_key_policy(paramiko.AutoAddPolicy())
    
    try:
        client.connect('192.168.10.119', username='root', password='T3lr3ds4t$$2026..')
        
        sql = """
        DO \\$\\$
        DECLARE
            tenant_id uuid;
            dev_id uuid;
        BEGIN
            -- Try to get a TenantId
            SELECT "Id" INTO tenant_id FROM org."Tenants" LIMIT 1;
            
            IF tenant_id IS NULL THEN
                -- if no tenant, use organization ID just in case
                SELECT "Id" INTO tenant_id FROM org."Organizations" LIMIT 1;
            END IF;
            
            IF tenant_id IS NOT NULL THEN
                SELECT "Id" INTO dev_id FROM devices."Devices" WHERE "DeviceName" = 'IsatDock Default' LIMIT 1;
                
                IF dev_id IS NULL THEN
                    INSERT INTO devices."Devices" (
                        "Id", "TenantId", "DeviceName", "SerialNumber", "Model", 
                        "FirmwareVersion", "Manufacturer", "Status", "DeviceTypeId", 
                        "AdapterId", "CreatedAt", "UpdatedAt", "Description", "LocationName"
                    ) VALUES (
                        gen_random_uuid(), tenant_id, 'IsatDock Default', 'N/A', 'IsatDock 2',
                        'Unknown', 'Beam', 1, 'isatdock-100', 'isatphone-adapter',
                        NOW(), NOW(), 'Auto-generated default docking station', ''
                    );
                END IF;
            END IF;
        END \\$\\$;
        """
        
        sftp = client.open_sftp()
        with sftp.file('/tmp/seed_device.sql', 'w') as f:
            f.write(sql.replace('\\$\\$', '$$'))
        sftp.close()
        
        cmd = 'docker exec -i etop-postgres psql -U postgres -d etop < /tmp/seed_device.sql'
        print(f"--- Running: {cmd} ---")
        stdin, stdout, stderr = client.exec_command(cmd)
        
        import sys
        sys.stdout.buffer.write(stdout.read())
        sys.stderr.buffer.write(stderr.read())
                
    finally:
        client.close()

if __name__ == '__main__':
    run()
