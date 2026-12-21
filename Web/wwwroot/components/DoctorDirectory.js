import { $ } from '../shared/dom.js'

export const template = /* HTML */ `
  <section id="directory" hidden>
    <div class="row">
      <h2>Mjekët e klinikës</h2>
      <button class="primary" id="addDoctor">+ Shto mjek</button>
    </div>
    <div id="doctorRows"></div>
  </section>
`

export function renderDirectory(items, staff, editDoctor) {
  $('directory').hidden = !staff
  $('doctorRows').replaceChildren()
  if (!staff) return
  for (const item of items) {
    const row = document.createElement('div'),
      info = document.createElement('div')
    row.className = 'row visit'
    const title = document.createElement('strong'),
      meta = document.createElement('span')
    title.textContent = item.display
    meta.textContent = item.specialty + ' · ' + item.username
    info.append(title, meta)
    const badge = document.createElement('em'),
      btn = document.createElement('button')
    badge.textContent = item.accepting ? 'Aktiv' : 'Pezulluar'
    if (!item.accepting) badge.className = 'paused'
    btn.textContent = 'Ndrysho'
    btn.onclick = () => editDoctor(item)
    row.append(info, badge, btn)
    $('doctorRows').append(row)
  }
}
