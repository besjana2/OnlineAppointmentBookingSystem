import { $, displayTime } from '../shared/dom.js'

export const template = /* HTML */ `
  <section id="log">
    <h2>Historiku i fundit</h2>
    <div id="history"></div>
  </section>
`

export function renderHistory(history, role) {
  $('history').replaceChildren()

  const labels = {
    addSlot: 'Orari u shtua',
    book: 'Kërkesë e re',
    move: 'Termini i ri',
    release: 'Orari i mëparshëm u lirua',
    cancel: 'Anuluar',
    confirm: 'Konfirmuar',
    reject: 'Refuzuar',
    open: 'Orari u hap',
    close: 'Orari u mbyll',
    import: 'Rezervim ekzistues',
  }
  for (const entry of history) {
    const row = document.createElement('div'),
      time = document.createElement('time')
    row.className = 'visit'
    row.textContent = [
      labels[entry.action],
      displayTime(entry.start),
      entry.doctor,
      role === 'patient' ? null : entry.patient,
    ]
      .filter(Boolean)
      .join(' · ')
    time.textContent = 'Regjistruar më ' + entry.at
    row.append(time)
    $('history').append(row)
  }
  if (!history.length) $('history').textContent = 'Nuk ka ende veprime.'
}
