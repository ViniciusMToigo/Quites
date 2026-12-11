import type { CapacitorConfig } from '@capacitor/cli';

/**
 * Capacitor packages the Angular build (webDir) as a native Android and iOS app.
 *
 * Two kinds of build:
 * - Store release (`npm run android:release`, which sets QUITES_RELEASE=1): the app is served from
 *   https://localhost and plain HTTP is not allowed, as Google Play expects. The APIs allow that origin
 *   (Cors:AllowedOrigins).
 * - Development (the other cap:* scripts): the local APIs run on plain HTTP on the developer's machine,
 *   so the app is served from http://localhost and cleartext traffic is allowed, letting the Web View
 *   call http://10.0.2.2:5080.
 */
const release = process.env['QUITES_RELEASE'] === '1';

const config: CapacitorConfig = {
  appId: 'com.ampridio.quites',
  appName: 'Quites',
  webDir: 'dist/web/browser',
  server: release
    ? { androidScheme: 'https' }
    : {
        androidScheme: 'http',
        cleartext: true,
      },
  plugins: {
    // The web app hides the launch screen when the opening animation starts
    // (src/app/core/opening/opening-animation.ts), so there is no blank screen while it loads.
    // If the web app fails to load, the launch screen still goes away after 3 seconds.
    SplashScreen: {
      launchShowDuration: 3000,
    },
  },
};

export default config;
