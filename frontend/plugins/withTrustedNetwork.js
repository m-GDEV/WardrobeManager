const { AndroidConfig, withAndroidManifest, withDangerousMod } = require('expo/config-plugins');
const fs = require('fs');
const path = require('path');

// Allows http servers, and https servers with a certificate the user installed on the phone.
const config = `<?xml version="1.0" encoding="utf-8"?>
<network-security-config>
  <base-config cleartextTrafficPermitted="true">
    <trust-anchors>
      <certificates src="system" />
      <certificates src="user" />
    </trust-anchors>
  </base-config>
</network-security-config>
`;

module.exports = (expo) =>
  withDangerousMod(
    withAndroidManifest(expo, (mod) => {
      AndroidConfig.Manifest.getMainApplicationOrThrow(mod.modResults).$['android:networkSecurityConfig'] = '@xml/network_security_config';
      return mod;
    }),
    ['android', (mod) => {
      const folder = path.join(mod.modRequest.platformProjectRoot, 'app/src/main/res/xml');
      fs.mkdirSync(folder, { recursive: true });
      fs.writeFileSync(path.join(folder, 'network_security_config.xml'), config);
      return mod;
    }],
  );
