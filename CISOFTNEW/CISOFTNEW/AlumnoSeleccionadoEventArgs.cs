using System;
using System.Collections.Generic;
using System.Text;

namespace CISOFTNEW
{
    // Datos que T_Buscar devuelve cuando se elige un alumno.
    public class AlumnoSeleccionadoEventArgs : EventArgs
    {
        public int StudentId { get; }
        public string StudentName { get; }

        public AlumnoSeleccionadoEventArgs(
            int studentId,
            string studentName)
        {
            StudentId = studentId;
            StudentName = studentName;
        }
    }
}
