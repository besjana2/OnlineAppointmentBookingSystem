import { notify } from './dom.js'

export function createMutation({ api, state, reload }) {
  return async function change(op, id, revision = 0) {
    try {
      await api(op, { id, from: state.from, revision })
      state.from = 0
      notify(
        {
          confirm: 'Vizita u konfirmua.',
          reject: 'Kërkesa u refuzua.',
          book: 'Orari u rezervua. Prit konfirmimin e mjekut.',
          move: 'Termini u ndryshua.',
          cancel: 'Termini u anulua.',
          open: 'Orari u hap.',
          close: 'Orari u mbyll.',
        }[op],
      )
    } catch (error) {
      notify(error.message)
    }
    await reload().catch((error) => notify(error.message))
  }
}
