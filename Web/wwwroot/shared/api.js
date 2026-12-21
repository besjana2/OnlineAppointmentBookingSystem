export function createApi(onUnauthorized) {
  return async function request(operation, data = {}) {
    const response = await fetch('/api/' + operation, {
      method: 'POST',
      headers: { 'Content-Type': 'application/json', 'X-Termini': '1' },
      body: JSON.stringify(data),
    })
    const result = await response.json().catch(() => ({}))
    if (!response.ok) {
      if (response.status === 401) onUnauthorized()
      throw new Error(result.error || 'Kërkesa dështoi.')
    }
    return result
  }
}
