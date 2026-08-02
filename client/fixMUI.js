const fs = require('fs');
const path = require('path');

function processDir(dir) {
  const files = fs.readdirSync(dir);
  for (const file of files) {
    const fullPath = path.join(dir, file);
    if (fs.statSync(fullPath).isDirectory()) {
      processDir(fullPath);
    } else if (fullPath.endsWith('.tsx')) {
      let content = fs.readFileSync(fullPath, 'utf8');
      
      // Fix fontWeight="xxx" inside Typography elements
      // First, handle the cases where sx is already present
      // Actually, to be safer and simpler, let's just use sx array or merge.
      // But a simple regex for the specific lines is easier.
      // E.g. <Typography variant="h4" fontWeight="700"> -> <Typography variant="h4" sx={{ fontWeight: '700' }}>
      
      // It's safer to just replace fontWeight="600" with sx={{ fontWeight: 600 }}
      content = content.replace(/fontWeight="([0-9]+)"/g, 'sx={{ fontWeight: $1 }}');
      
      // Fix display="block" in Typography
      content = content.replace(/display="block"/g, 'sx={{ display: \'block\' }}');
      
      fs.writeFileSync(fullPath, content, 'utf8');
    }
  }
}

processDir(path.join(__dirname, 'src'));
