import { $, element, displayTime } from '../shared/dom.js'

export const template = /* HTML */ ` <section id="mine"></section> `

export function renderVisits({ slots, role, from }, selectMove, ask) {
  const mine = $('mine')
  mine.hidden = role !== 'patient'
  mine.replaceChildren(element('h2', 'Terminet e mia'))
  if (mine.hidden) return
  const visits = slots.filter((slot) => slot.state === 'mine')
  if (!visits.length) mine.append('Nuk ke termine të rezervuara.')
  for (const slot of visits) {
    const row = element('div', '', 'row visit')
    const description = [slot.doctor, displayTime(slot.start)]
    if (slot.status)
      description.push(slot.status === 'confirmed' ? 'Konfirmuar' : 'Në pritje')
    const move = element('button', from === slot.id ? 'Hiq dorë' : 'Ndrysho')
    move.onclick = () => selectMove(from === slot.id ? 0 : slot.id)
    const cancel = element('button', 'Anulo')
    cancel.onclick = () => ask('cancel', slot)
    row.append(element('b', description.join(' · ')), move, cancel)
    mine.append(row)
  }
}
