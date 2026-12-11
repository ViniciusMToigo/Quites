// Builds the Android App Bundle (.aab) to upload to Google Play:
//   npm run android:release -- 3 1.2.0      (versionCode 3, versionName "1.2.0")
// The version code must go up with every upload. Signing uses android/keystore.properties
// (see README, "Publishing on Google Play"); without it the bundle is built unsigned.
import { execSync } from 'node:child_process';
import { existsSync } from 'node:fs';

const [versionCode, versionName] = process.argv.slice(2);
if (!versionCode || !/^\d+$/.test(versionCode)) {
  console.error('Usage: npm run android:release -- <versionCode> [versionName]   e.g. -- 1 1.0.0');
  process.exit(1);
}

const run = (command, options = {}) => execSync(command, { stdio: 'inherit', ...options });
const env = { ...process.env, QUITES_RELEASE: '1' };

run('npx ng build', { env });
run('npx cap sync android', { env });

const gradle = process.platform === 'win32' ? 'gradlew.bat' : './gradlew';
const props = [`-PversionCode=${versionCode}`, versionName ? `-PversionName=${versionName}` : '']
  .filter(Boolean)
  .join(' ');
run(`${gradle} bundleRelease ${props}`, { cwd: 'android', env });

const bundle = 'android/app/build/outputs/bundle/release/app-release.aab';
console.log(existsSync(bundle) ? `\nReady: web/${bundle}` : '\nBuild finished, but no bundle was found.');
if (!existsSync('android/keystore.properties')) {
  console.warn('Warning: android/keystore.properties is missing, so the bundle is NOT signed.');
}
