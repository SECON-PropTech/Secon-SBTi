import { readFileSync } from 'node:fs'
import { Agent } from 'node:https'
import { homedir } from 'node:os'
import { join } from 'node:path'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

export default defineConfig(({ command }) => {
  const config = {
    plugins: [react()],
  }

  // Building static files does not require a developer's private certificate.
  if (command === 'build') {
    return config
  }

  const certificateDirectory = join(homedir(), '.aspnet', 'https')
  const certificate = readFileSync(
    join(certificateDirectory, 'secon-local.pem'),
  )
  const privateKey = readFileSync(
    join(certificateDirectory, 'secon-local.key'),
  )

  return {
    ...config,
    server: {
      host: 'localhost',
      port: 5173,
      strictPort: true,
      https: {
        cert: certificate,
        key: privateKey,
      },
      proxy: {
        '/api': {
          target: 'https://localhost:5101',
          changeOrigin: true,
          secure: true,
          agent: new Agent({
            ca: certificate,
          }),
        },
      },
    },
  }
})
