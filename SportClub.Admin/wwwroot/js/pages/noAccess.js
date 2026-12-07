import { logout } from '../services/auth/index.js';

document.getElementById('noaccess-logout').addEventListener('click', async () => {
  await logout();
  window.location.assign('/Account/Login');
});
