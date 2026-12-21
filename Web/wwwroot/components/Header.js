import { $, notify } from '../shared/dom.js'

export const template = /* HTML */ `
  <header>
    <div class="bar">
      <div class="brand">
        <svg viewBox="0 0 36 36" aria-hidden="true">
          <rect width="36" height="36" rx="11" fill="#66e5c5" />
          <path
            d="M6 19h6l4-10 5 18 3-8h6"
            stroke="#082521"
            stroke-width="3"
            stroke-linecap="round"
            stroke-linejoin="round"
            fill="none"
          /></svg
        >Termini
      </div>
      <div class="row">
        <span id="who" hidden></span
        ><button id="out" hidden>
          <svg viewBox="0 0 24 24">
            <path d="M10 4H4v16h6m-1-8h12m-5-5 5 5-5 5" /></svg
          >Dil
        </button>
      </div>
    </div>
  </header>
`

export function bindLogout(api) {
  $('out').onclick = async () => {
    try {
      await api('logout')
      location.reload()
    } catch (error) {
      notify(error.message)
    }
  }
}
export function setUser(user) {
  $('out').hidden = !user
  $('who').hidden = !user
  $('who').textContent = user || ''
}
