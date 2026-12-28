import assert from 'node:assert/strict'
import { createServer as createHttpServer } from 'node:http'
import { once } from 'node:events'
import { fileURLToPath } from 'node:url'
import { createServer as createViteServer } from 'vite'

const apiServer = createHttpServer((request, response) => {
  response.writeHead(200, { 'Content-Type': 'application/json' })
  response.end(JSON.stringify({ routedTo: 'api', path: request.url }))
})

apiServer.listen(0, '127.0.0.1')
await once(apiServer, 'listening')

const apiAddress = apiServer.address()
if (!apiAddress || typeof apiAddress === 'string') {
  throw new Error('Unable to determine the mock API server port.')
}

process.env.VITE_API_PROXY_TARGET = `http://127.0.0.1:${apiAddress.port}`

let vite
try {
  vite = await createViteServer({
    configFile: fileURLToPath(new URL('../vite.config.ts', import.meta.url)),
    server: {
      host: '127.0.0.1',
      port: 0,
      strictPort: false,
    },
  })
  await vite.listen()

  const address = vite.httpServer.address()
  if (!address || typeof address === 'string') {
    throw new Error('Unable to determine the Vite server port.')
  }

  const response = await fetch(`http://127.0.0.1:${address.port}/api/auth/refresh`, {
    method: 'POST',
  })
  assert.equal(response.status, 200)
  assert.deepEqual(await response.json(), {
    routedTo: 'api',
    path: '/api/auth/refresh',
  })
  console.log('Vite forwarded /api/auth/refresh to the configured API origin.')
} finally {
  await vite?.close()
  await new Promise((resolve, reject) => {
    apiServer.close((error) => error ? reject(error) : resolve())
  })
}
