import { AppConfig, resolveAppConfig } from './app-config';

describe('resolveAppConfig', () => {
  const local: AppConfig = {
    authApiUrl: 'http://localhost:5090/api',
    apiUrl: 'http://localhost:5080/api',
    webUrl: 'http://localhost:4200',
  };

  it('keeps localhost in the browser and on iOS', () => {
    expect(resolveAppConfig(local, 'web')).toEqual(local);
    expect(resolveAppConfig(local, 'ios')).toEqual(local);
  });

  it('points the Android app to the host machine through the emulator alias', () => {
    expect(resolveAppConfig(local, 'android')).toEqual({
      authApiUrl: 'http://10.0.2.2:5090/api',
      apiUrl: 'http://10.0.2.2:5080/api',
      // Links shared with other people keep the address they can open.
      webUrl: 'http://localhost:4200',
    });
  });

  it('leaves real server addresses untouched on Android', () => {
    const deployed: AppConfig = {
      authApiUrl: 'https://auth.quites.example/api',
      apiUrl: 'https://api.quites.example/api',
      webUrl: 'https://quites.example',
    };

    expect(resolveAppConfig(deployed, 'android')).toEqual(deployed);
  });
});
