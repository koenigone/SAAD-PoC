import Dialog from './Dialog'

export type InfoTopic = 'signin-help' | 'accessibility' | 'manual'

const topics: Record<InfoTopic, { title: string; text: string[] }> = {
  'signin-help': {
    title: 'Need help signing in?',
    text: [
      'Use the same username and password as for other university systems.',
      'If you cannot sign in, contact the IT Service Desk.',
    ],
  },
  accessibility: {
    title: 'Accessibility statement',
    text: [
      'This app aims to meet WCAG 2.2 level AA. You can use it with a keyboard, a screen reader and zoom up to 400%.',
      'If something does not work for you, tell your tutor or the IT Service Desk.',
    ],
  },
  manual: {
    title: 'Your tutor can record you manually',
    text: [
      'If the code does not work, or you cannot use the app, tell your tutor during the class.',
      'They can record your attendance for you.',
    ],
  },
}

/** Short information opened by the text links. They have no screen in Figma, so they reuse the help dialog. */
function InfoDialog({ topic, onClose, sheet }: { topic: InfoTopic | null; onClose: () => void; sheet: boolean }) {
  const content = topic ? topics[topic] : null
  return (
    <Dialog title={content?.title ?? ''} open={!!topic} onClose={onClose} sheet={sheet}>
      {content?.text.map((line) => <p key={line}>{line}</p>)}
    </Dialog>
  )
}

export default InfoDialog
