import { $, displayTime } from '../shared/dom.js'

export const template = /* HTML */ `
  <dialog id="slotDialog" aria-labelledby="slotTitle">
    <form id="slotForm">
      <div class="row">
        <h2 id="slotTitle">Shto orar të ri</h2>
        <button id="slotClose" type="button" aria-label="Mbyll">×</button>
      </div>
      <p>Orari do të jetë menjëherë i disponueshëm për rezervim.</p>
      <label>Mjeku<select required id="slotDoctor"></select></label>
      <p id="slotSpecialty" style="margin-top:-8px"></p>
      <div class="row">
        <label>Data<input required type="date" id="slotDate" /></label
        ><label
          >Ora<input required type="time" step="60" id="slotTime"
        /></label>
      </div>
      <p id="slotError" role="alert"></p>
      <div class="row">
        <button id="slotBack" type="button">Kthehu</button
        ><button id="slotSave" class="primary">Shto orarin</button>
      </div>
    </form>
  </dialog>
`

export function bindSlotForm({ api, state, reload, select }) {
  $('addSlot').onclick = () => {
    const { slots } = state
    const available = [...$('doctor').options].filter((opt) =>
      slots.some((s) => s.doctor === opt.value && s.accepting),
    )
    if (!available.length) {
      $('msg').textContent = 'Nuk ka mjekë që pranojnë rezervime.'
      return
    }
    $('slotDoctor').replaceChildren(
      ...available.map((opt) => new Option(opt.value, opt.value)),
    )
    if (available.some((opt) => opt.value === $('doctor').value))
      $('slotDoctor').value = $('doctor').value
    $('slotDoctor').onchange = () => {
      $('slotSpecialty').textContent =
        slots.find((s) => s.doctor === $('slotDoctor').value)?.specialty || ''
    }
    $('slotDoctor').onchange()
    $('slotDate').value = $('day').value
    $('slotTime').value = ''
    $('slotError').textContent = ''
    $('slotDialog').showModal()
    $('slotTime').focus()
  }
  $('slotClose').onclick = $('slotBack').onclick = () => $('slotDialog').close()
  $('slotForm').onsubmit = async (e) => {
    e.preventDefault()
    if ($('slotSave').disabled) return
    const doctor = $('slotDoctor').value,
      day = $('slotDate').value
    const start = day + ' ' + $('slotTime').value
    $('slotSave').disabled = true
    try {
      await api('addSlot', { doctor, start })
      $('slotDialog').close()
      $('msg').textContent =
        'Orari u shtua për ' + doctor + ' · ' + displayTime(start)
      await reload()
      select(doctor, day)
    } catch (err) {
      if ($('slotDialog').open) $('slotError').textContent = err.message
      else $('msg').textContent = err.message
    } finally {
      $('slotSave').disabled = false
    }
  }
}
