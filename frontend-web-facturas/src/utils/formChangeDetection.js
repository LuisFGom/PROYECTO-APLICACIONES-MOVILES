/**
 * Utilidad para detectar cambios en formularios y mostrar confirmación
 * Previene que el usuario pierda datos sin confirmación
 */
import Swal from 'sweetalert2'

export class FormChangeDetection {
  /**
   * Obtiene el estado inicial de todos los campos del formulario
   */
  static getInitialFormState(form) {
    const state = {}
    const inputs = form.querySelectorAll('input, textarea, select')
    
    inputs.forEach(input => {
      if (input.id) {
        state[input.id] = input.value
      }
    })
    
    return state
  }

  /**
   * Verifica si el formulario tiene cambios respecto al estado inicial
   */
  static hasFormChanged(form, initialState) {
    const inputs = form.querySelectorAll('input, textarea, select')
    
    for (const input of inputs) {
      if (input.id && initialState.hasOwnProperty(input.id)) {
        if (input.value !== initialState[input.id]) {
          return true
        }
      }
    }
    
    return false
  }

  /**
   * Muestra un modal de confirmación para salir sin guardar
   * Retorna una promesa que se resuelve con true si el usuario quiere salir, false si quiere quedarse
   */
  static showConfirmationModal() {
    return Swal.fire({
      title: '¿Descartar cambios?',
      text: 'Tienes datos ingresados que se perderán. ¿Estás seguro de que deseas salir?',
      icon: 'warning',
      showCancelButton: true,
      confirmButtonColor: '#EF4444',
      cancelButtonColor: '#94A3B8',
      confirmButtonText: 'Sí, salir',
      cancelButtonText: 'No, volver',
      reverseButtons: true,
      allowOutsideClick: false,
      allowEscapeKey: false
    }).then(result => result.isConfirmed)
  }

  /**
   * Configura la detección de cambios para un formulario
   * @param {HTMLFormElement} form - El formulario a monitorear
   * @param {Function} onConfirmExit - Función a ejecutar cuando el usuario confirma salir
   * @param {HTMLElement} closeButton - El botón X del modal (opcional)
   */
  static setupFormChangeDetection(form, onConfirmExit, closeButton = null) {
    if (!form) return

    // Guardar el estado inicial del formulario
    const initialState = this.getInitialFormState(form)

    // Función para manejar intentos de cierre
    const handleExitAttempt = async (e) => {
      // Prevenir el cierre inmediato
      if (e && e.preventDefault) {
        e.preventDefault()
      }
      if (e && e.stopPropagation) {
        e.stopPropagation()
      }

      // Verificar si hay cambios
      const hasChanged = this.hasFormChanged(form, initialState)

      if (hasChanged) {
        // Mostrar confirmación
        const confirmed = await this.showConfirmationModal()
        
        if (confirmed) {
          // Usuario quiere salir
          if (onConfirmExit && typeof onConfirmExit === 'function') {
            onConfirmExit()
          }
        }
        // Si el usuario cancela, no hacemos nada (se queda en el modal)
      } else {
        // No hay cambios, permitir salir directamente
        if (onConfirmExit && typeof onConfirmExit === 'function') {
          onConfirmExit()
        }
      }
    }

    // Agregar listener al botón de cancelar si existe
    const cancelButtons = document.querySelectorAll(
      '.btn-cancel-producto-modal, .btn-cancel-usuario-modal, .btn-cancel-modal'
    )
    
    cancelButtons.forEach(btn => {
      btn.addEventListener('click', handleExitAttempt)
    })

    // Reemplazar el botón X para que no tenga listeners de GlobalModal
    if (closeButton || true) {
      const closeBtnId = closeButton ? closeButton.id : 'globalModalClose'
      const originalCloseBtn = document.getElementById(closeBtnId)
      
      if (originalCloseBtn) {
        // Crear un clon sin listeners
        const newCloseBtn = originalCloseBtn.cloneNode(true)
        originalCloseBtn.parentNode.replaceChild(newCloseBtn, originalCloseBtn)
        
        // Agregar solo nuestro listener al botón X
        newCloseBtn.addEventListener('click', handleExitAttempt)
      }
    }

    // Retornar una función para remover los listeners si es necesario
    return {
      remove: () => {
        cancelButtons.forEach(btn => {
          btn.removeEventListener('click', handleExitAttempt)
        })
      }
    }
  }
}
