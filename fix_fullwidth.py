import os

client_src = os.path.join("client", "src")

for root, _, files in os.walk(client_src):
    for file in files:
        if file.endswith(".tsx"):
            path = os.path.join(root, file)
            with open(path, "r", encoding="utf-8") as f:
                content = f.read()
            
            if "fullWidth={{ xs: true, sm: false }}" in content:
                print(f"Fixing {path}")
                content = content.replace("fullWidth={{ xs: true, sm: false }}", "sx={{ width: { xs: '100%', sm: 'auto' } }}")
                
                with open(path, "w", encoding="utf-8") as f:
                    f.write(content)
