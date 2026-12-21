import { $, notify } from '../shared/dom.js'

export const template = /* HTML */ `
  <div id="auth">
    <div class="intro">
      <small>PORTALI I KLINIKËS</small>
      <h1>Vizita jote,<br /><span>në orarin tënd.</span></h1>
      <p>
        Zgjidh mjekun, rezervo një termin dhe ndiq konfirmimin e vizitës në një
        vend.
      </p>
      <svg class="pulse" viewBox="0 0 560 160" aria-hidden="true">
        <defs>
          <pattern
            id="lines"
            width="24"
            height="24"
            patternUnits="userSpaceOnUse"
          >
            <path d="M24 0H0V24" stroke="#5483a4" fill="none" opacity=".27" />
          </pattern>
          <linearGradient id="wave">
            <stop stop-color="#57dec5" stop-opacity="0" />
            <stop offset=".24" stop-color="#57dec5" />
            <stop offset=".65" stop-color="#87ebdb" />
            <stop offset="1" stop-color="#73b9ff" stop-opacity="0" />
          </linearGradient>
        </defs>
        <rect width="560" height="160" fill="url(#lines)" />
        <path
          d="M0 88H85Q98 88 105 76T124 76Q132 88 143 88H165L177 101 195 19 214 140 231 70 242 88H266C294 88 293 49 317 60S333 88 358 88H560"
          stroke="url(#wave)"
          fill="none"
          stroke-width="3.5"
          stroke-linejoin="round"
        />
        <circle cx="358" cy="88" r="14" fill="#73e2cc" opacity=".14" />
        <circle cx="358" cy="88" r="5" fill="#96f8df" />
      </svg>
    </div>
    <section class="signin">
      <h2>Hyr në portal</h2>
      <p>Përdor të dhënat e llogarisë sate.</p>
      <form id="form">
        <label
          >Emri i përdoruesit<input
            id="username"
            required
            minlength="3"
            placeholder="Emri i përdoruesit"
            autocomplete="username"
        /></label>
        <label for="pass">Fjalëkalimi</label>
        <div class="password">
          <input
            id="pass"
            type="password"
            minlength="8"
            required
            autocomplete="current-password"
            placeholder="••••••••"
          /><button
            type="button"
            id="reveal"
            aria-label="Shfaq fjalëkalimin"
            aria-pressed="false"
          >
            <svg viewBox="0 0 24 24">
              <path d="M2 12Q12 -3 22 12Q12 27 2 12Z" />
              <circle cx="12" cy="12" r="3" />
              <path id="slash" d="M3 3l18 18" />
            </svg>
          </button>
        </div>
        <button class="primary" value="login">
          Kyçu <svg viewBox="0 0 24 24"><path d="M4 12h16m-6-6 6 6-6 6" /></svg>
        </button>
        <div class="register">
          Pacient i ri? <button value="register">Krijo llogari</button>
        </div>
      </form>
    </section>
  </div>
`

export function bindAuth(api, reload) {
  $('reveal').onclick = () => {
    const visible = $('pass').type === 'password'
    $('pass').type = visible ? 'text' : 'password'
    $('reveal').setAttribute('aria-pressed', String(visible))
    $('reveal').setAttribute(
      'aria-label',
      visible ? 'Fshih fjalëkalimin' : 'Shfaq fjalëkalimin',
    )
  }

  $('form').onsubmit = async (event) => {
    event.preventDefault()
    try {
      await api(event.submitter?.value ?? 'login', {
        name: $('username').value,
        pass: $('pass').value,
      })
      $('form').reset()
      if ($('pass').type === 'text') $('reveal')?.click()
      notify('')
      await reload()
    } catch (error) {
      notify(error.message)
    }
  }
}
