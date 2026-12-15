import {defineConfig} from 'vite';import react from '@vitejs/plugin-react';
export default defineConfig({plugins:[react()],define:{__APP_VERSION__:JSON.stringify('17.4.77')},build:{cssCodeSplit:false},server:{host:'0.0.0.0',allowedHosts:['.e2b.app','localhost'],proxy:{'/api':{target:'http://127.0.0.1:5080',changeOrigin:false}}}});
