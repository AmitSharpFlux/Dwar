import { useTranslation } from 'react-i18next'
import { BrowserRouter } from 'react-router-dom'
import { AppRoutes } from './routes/AppRoutes'
import { ToastProvider } from './components/common/Toast/ToastProvider'
import { ConfirmDialogProvider } from './components/common/ConfirmDialog/ConfirmDialogProvider'
import './i18n'

export default function App() {
  // Re-render the whole route tree when the language changes, so every translated string updates at once.
  const { i18n } = useTranslation()
  return (
    <ToastProvider>
      <ConfirmDialogProvider>
        <BrowserRouter>
          <AppRoutes key={i18n.language} />
        </BrowserRouter>
      </ConfirmDialogProvider>
    </ToastProvider>
  )
}
