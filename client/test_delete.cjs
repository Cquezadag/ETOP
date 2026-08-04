const { chromium } = require('playwright');

(async () => {
  const browser = await chromium.launch({ headless: true });
  const page = await browser.newPage();
  
  page.on('console', msg => console.log('BROWSER CONSOLE:', msg.text()));
  page.on('pageerror', err => console.log('BROWSER ERROR:', err));

  try {
    await page.goto('http://localhost:3000/devices');
    
    // Login if redirected
    if (page.url().includes('login')) {
      await page.fill('input[type="text"]', 'admin'); // Assuming email or username
      await page.fill('input[type="password"]', 'admin123'); // Adjust if needed
      await page.click('button[type="submit"]');
      await page.waitForNavigation();
    }
    
    await page.goto('http://localhost:3000/devices');
    await page.waitForSelector('text=Delete', { timeout: 10000 });
    
    console.log('Clicking Delete...');
    await page.click('text=Delete');
    
    // Wait a bit to see if modal opens
    await page.waitForTimeout(2000);
    
    await page.screenshot({ path: 'screenshot_after_delete_click.png' });
    console.log('Screenshot saved.');
    
    // Attempt to click confirm in the modal if it exists
    const confirmBtn = await page.$('button:has-text("Delete")');
    if (confirmBtn) {
       console.log('Confirm button found in modal');
    } else {
       console.log('Confirm button NOT found in modal');
    }
  } catch (err) {
    console.error('Script Error:', err);
  } finally {
    await browser.close();
  }
})();
