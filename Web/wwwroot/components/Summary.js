import { $, displayTime } from '../shared/dom.js'

export const template = /* HTML */ `
  <section id="summary" hidden>
    <h2>Pasqyra e orareve të ardhshme</h2>
    <div id="metrics"></div>
    <div id="pending"></div>
  </section>
`

export function renderSummary({ role, slots }, ask) {
  const doctor = role === 'doctor'
  $('summary').hidden = role === 'patient'
  $('metrics').replaceChildren()
  $('pending').replaceChildren()
  if (role !== 'patient') {
    for (const [key, label] of Object.entries({
      free: 'Të lira',
      pending: 'Në pritje',
      confirmed: 'Konfirmuar',
      closed: 'Mbyllur',
    })) {
      const item = document.createElement('div'),
        num = document.createElement('strong')
      num.textContent = slots.filter(
        (s) => s.state === key || s.status === key,
      ).length
      item.dataset.metric = key
      item.append(num, label)
      $('metrics').append(item)
    }
    if (doctor) {
      const queue = slots.filter((s) => s.status === 'pending')
      $('pending').textContent = queue.length
        ? 'Kërkesat për shqyrtim'
        : 'Nuk ka kërkesa në pritje.'
      for (const s of queue) {
        const row = document.createElement('div')
        row.className = 'row visit'
        const request = document.createElement('b')
        request.textContent = displayTime(s.start) + ' · ' + s.patient
        row.append(request)
        for (const [op, label] of [
          ['confirm', 'Konfirmo'],
          ['reject', 'Refuzo'],
        ]) {
          const btn = document.createElement('button')
          btn.dataset.action = op
          btn.textContent = label
          btn.onclick = () => ask(op, s)
          row.append(btn)
        }
        $('pending').append(row)
      }
    }
  }
}
