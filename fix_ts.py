import os

layout_path = os.path.join("client", "src", "components", "Layout.tsx")
device_detail_path = os.path.join("client", "src", "pages", "DeviceDetailPage.tsx")

with open(layout_path, "r", encoding="utf-8") as f:
    layout_content = f.read()

layout_content = layout_content.replace(
    "primaryTypographyProps={{ fontSize: '0.9rem', fontWeight: isActive ? 600 : 400 }}",
    "sx={{ '& .MuiListItemText-primary': { fontSize: '0.9rem', fontWeight: isActive ? 600 : 400 } }}"
)
layout_content = layout_content.replace(
    "primaryTypographyProps={{ fontSize: '0.9rem' }}",
    "sx={{ '& .MuiListItemText-primary': { fontSize: '0.9rem' } }}"
)
layout_content = layout_content.replace(
    "onClick={() => { handleOpenLangMenu(document.body); setMobileOpen(false); }}",
    "onClick={(e) => { handleOpenLangMenu(e); setMobileOpen(false); }}"
)

with open(layout_path, "w", encoding="utf-8") as f:
    f.write(layout_content)


with open(device_detail_path, "r", encoding="utf-8") as f:
    detail_content = f.read()

lines = detail_content.split('\n')
for i, line in enumerate(lines):
    if "const { data: recordings = [] } = useQuery({ queryKey: ['recordings', id], queryFn: () => api.getRecordings(id || ''), enabled: !!id });" in line:
        lines[i] = ""
        break # Remove first occurrence

detail_content = '\n'.join(lines)
detail_content = detail_content.replace("InputLabelProps={{ shrink: true }}", "slotProps={{ inputLabel: { shrink: true } }}")

with open(device_detail_path, "w", encoding="utf-8") as f:
    f.write(detail_content)

print("Fixed layout and device detail.")
