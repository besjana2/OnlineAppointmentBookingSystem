import { $, displayTime } from '../shared/dom.js'

export const template = /* HTML */ `
  <dialog
    id="decision"
    aria-labelledby="question"
    aria-describedby="explanation"
  >
    <form method="dialog">
      <div class="row">
        <span id="symbol" aria-hidden="true"
          ><svg viewBox="0 0 24 24">
            <rect x="3" y="5" width="18" height="16" rx="3" />
            <path d="M7 3v4m10-4v4M3 10h18" />
            <path id="mark" /></svg
        ></span>
        <button type="button" id="dismiss" aria-label="Mbyll">
          <svg viewBox="0 0 24 24" aria-hidden="true">
            <path d="M6 6l12 12M6 18L18 6" />
          </svg>
        </button>
      </div>
      <h2 id="question"></h2>
      <p id="explanation"></p>
      <dl id="details"></dl>
      <div class="actions">
        <button class="back" type="button" autofocus>Kthehu</button
        ><button id="approve" value="yes"></button>
      </div>
    </form>
  </dialog>
`

export function createDecision(state, change) {
  const dialog = $('decision')
  let submitting = false
  $('dismiss').onclick = dialog.querySelector('.back').onclick = () =>
    dialog.close('back')
  dialog.onclick = (e) => {
    const r = dialog.getBoundingClientRect()
    if (
      e.target === dialog &&
      (e.clientX < r.left ||
        e.clientX > r.right ||
        e.clientY < r.top ||
        e.clientY > r.bottom)
    )
      dialog.close('back')
  }
  return function ask(op, s) {
    const { slots, from } = state
    if (submitting || dialog.open) return
    const key = op === 'toggle' ? (s.state === 'free' ? 'close' : 'open') : op
    const [title, description, action] = {
      book: [
        'Ta rezervosh këtë termin?',
        'Mjeku do ta shqyrtojë kërkesën. Statusin e gjen te terminet e tua.',
        'Dërgo kërkesën',
      ],
      move: [
        'Ta ndryshosh terminin?',
        'Orari i vjetër lirohet pasi të rezervohet i riu. Mjeku duhet ta konfirmojë sërish vizitën.',
        'Ndrysho terminin',
      ],
      cancel: [
        'Ta anulosh vizitën?',
        'Orari do të lirohet për pacientët e tjerë. Për një vizitë tjetër duhet të rezervosh përsëri.',
        'Anulo vizitën',
      ],
      confirm: [
        'Ta konfirmosh vizitën?',
        'Pacienti do ta shohë vizitën si të konfirmuar.',
        'Konfirmo vizitën',
      ],
      reject: [
        'Ta refuzosh kërkesën?',
        'Pacienti do ta shohë refuzimin në historik dhe orari do të lirohet.',
        'Refuzo kërkesën',
      ],
      close: [
        'Ta mbyllësh orarin?',
        'Pacientët nuk do të mund ta rezervojnë këtë orë derisa ta hapësh përsëri.',
        'Mbyll orarin',
      ],
      open: [
        'Ta hapësh orarin?',
        'Pacientët do të mund të rezervojnë këtë orë.',
        'Hap orarin',
      ],
    }[key]
    const danger = ['cancel', 'reject', 'close'].includes(key)
    dialog.dataset.danger = String(danger)
    $('mark').setAttribute('d', danger ? 'M10 14l4 4m0-4-4 4' : 'M9 16l2 2 4-4')
    $('question').textContent = title
    $('explanation').textContent = description
    $('approve').textContent = action
    $('details').replaceChildren()
    function detail(label, value) {
      const line = document.createElement('div'),
        dt = document.createElement('dt'),
        dd = document.createElement('dd')
      dt.textContent = label
      dd.textContent = value
      line.append(dt, dd)
      $('details').append(line)
    }
    if (s.patient) detail('Pacienti', s.patient)
    const previous =
      op === 'move' ? slots.find((item) => item.id === from) : null
    const newDoctor = previous && previous.doctor !== s.doctor
    if (newDoctor) detail('Mjeku aktual', previous.doctor)
    if (previous) detail('Orari aktual', displayTime(previous.start))
    detail(newDoctor ? 'Mjeku i ri' : 'Mjeku', s.doctor)
    detail(previous ? 'Orari i ri' : 'Data dhe ora', displayTime(s.start))
    dialog.returnValue = ''
    dialog.onclose = async () => {
      if (dialog.returnValue !== 'yes' || submitting) return
      submitting = true
      try {
        await change(op, s.id, s.revision)
      } finally {
        submitting = false
      }
    }
    dialog.showModal()
  }
}
