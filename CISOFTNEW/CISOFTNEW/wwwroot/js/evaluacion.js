// Teclado y pegado de la hoja de evaluación (Pantallas/Evaluacion.razor).
// Las celdas son <input class="celda" data-fila="0" data-col="0" data-tope="100">. Cada celda se
// guarda sola al salir de ella (evento change de Blazor); aquí se mueve el foco como en Excel, se
// reparte lo que se pega desde Excel (varias filas/columnas separadas por tabuladores y saltos de
// línea) y no se deja salir de una celda con una calificación inválida (fuera de 0 a 100, o de 0 al
// máximo de la columna, o faltas que no son un entero de 0 a los días de clase). Escape la regresa.
// Las mismas reglas que ServicioEvaluaciones.Leer, que las vuelve a revisar al guardar.
window.evaluacion = {
    iniciar: function (contenedor, dotnet) {
        if (!contenedor || contenedor.dataset.listo) return;
        contenedor.dataset.listo = "1";

        function celda(fila, col) {
            return contenedor.querySelector('input.celda[data-fila="' + fila + '"][data-col="' + col + '"]');
        }

        // Mensaje de error de lo escrito en la celda, o "" si es válido (vacío = sin calificar)
        function errorDe(t) {
            if (t.readOnly) return "";

            var texto = t.value.trim().replace(",", ".");
            if (texto === "") return "";

            if (!/^-?(\d+\.?\d*|\.\d+)$/.test(texto))
                return '"' + t.value.trim() + '" no es un número.';

            var numero = parseFloat(texto);
            var tope = parseFloat(t.dataset.tope);

            if (t.dataset.asistencia) {
                if (isNaN(tope)) return "Captura primero los días de clase (clic en el encabezado de la columna).";
                if (numero < 0 || numero > tope || numero !== Math.floor(numero))
                    return "Las faltas deben ser un número entero entre 0 y " + tope + " (los días de clase).";
                return "";
            }

            if (isNaN(tope)) tope = 100;
            if (numero < 0 || numero > tope)
                return t.dataset.conMaximo
                    ? "Debe estar entre 0 y " + tope + " (el máximo de la columna)."
                    : "La calificación debe estar entre 0 y 100.";

            return "";
        }

        // true si la celda es válida; si no, muestra el mensaje junto a la celda y la deja seleccionada
        function revisar(t) {
            var error = errorDe(t);
            t.setCustomValidity(error);
            t.classList.toggle("invalida", error !== "");
            if (error === "") return true;

            t.reportValidity();
            t.select();
            return false;
        }

        function mover(actual, dFila, dCol) {
            if (!revisar(actual)) return true;   // se queda en la celda


            var destino = celda(
                parseInt(actual.dataset.fila, 10) + dFila,
                parseInt(actual.dataset.col, 10) + dCol);

            if (destino) {
                destino.focus();
                return true;
            }
            return false;
        }

        // Al entrar a una celda se selecciona su contenido: escribir reemplaza el valor.
        // Se recuerda el valor original para que Escape lo regrese.
        contenedor.addEventListener("focusin", function (e) {
            if (!e.target.matches("input.celda")) return;
            // Al regresar a una celda inválida se conserva el valor original de cuando se entró
            if (e.target.dataset.atrapada) delete e.target.dataset.atrapada;
            else e.target.dataset.original = e.target.value;
            e.target.select();
        });

        // Salir con el mouse: si lo escrito no es válido, el foco regresa a la celda. Solo dentro de la
        // hoja (otra celda, un encabezado o un espacio vacío); los botones de arriba y las ventanas
        // siguen funcionando, y la celda queda en rojo sin guardarse.
        contenedor.addEventListener("focusout", function (e) {
            var t = e.target;
            if (!t.matches("input.celda") || errorDe(t) === "") return;

            setTimeout(function () {
                if (!document.body.contains(t)) return;   // la hoja ya se cerró

                var activo = document.activeElement;
                var dentro = !activo || activo === document.body || contenedor.contains(activo);
                if (!dentro || activo === t) return;

                t.dataset.atrapada = "1";
                t.focus();
                revisar(t);
            }, 0);
        });

        // Al corregir se quita la marca; se vuelve a revisar al intentar salir
        contenedor.addEventListener("input", function (e) {
            if (!e.target.matches("input.celda")) return;
            e.target.setCustomValidity("");
            e.target.classList.remove("invalida");
        });

        contenedor.addEventListener("keydown", function (e) {
            var t = e.target;
            if (!t.matches("input.celda")) return;

            var inicio = t.selectionStart, fin = t.selectionEnd, largo = t.value.length;
            var todoSeleccionado = inicio === 0 && fin === largo;

            switch (e.key) {
                case "Enter":
                    // Enter baja, Shift + Enter sube (como en Excel)
                    e.preventDefault();
                    if (!mover(t, e.shiftKey ? -1 : 1, 0) && revisar(t)) t.blur();
                    break;
                case "Tab":
                    if (!revisar(t)) e.preventDefault();
                    break;
                case "ArrowDown":
                    e.preventDefault();
                    mover(t, 1, 0);
                    break;
                case "ArrowUp":
                    e.preventDefault();
                    mover(t, -1, 0);
                    break;
                case "ArrowLeft":
                    // Solo cambia de celda si el cursor ya está al inicio
                    if (todoSeleccionado || (inicio === 0 && fin === 0)) {
                        if (mover(t, 0, -1)) e.preventDefault();
                    }
                    break;
                case "ArrowRight":
                    if (todoSeleccionado || (inicio === largo && fin === largo)) {
                        if (mover(t, 0, 1)) e.preventDefault();
                    }
                    break;
                case "Escape":
                    // Regresa al valor que tenía la celda al entrar (o la deja vacía si ese tampoco era válido)
                    t.value = t.dataset.original || "";
                    if (errorDe(t) !== "") t.value = "";
                    t.setCustomValidity("");
                    t.classList.remove("invalida");
                    t.select();
                    break;
            }
        });

        contenedor.addEventListener("paste", function (e) {
            var t = e.target;
            if (!t.matches("input.celda")) return;

            var texto = (e.clipboardData || window.clipboardData).getData("text");
            if (!texto) return;

            // Un solo valor: se pega normal dentro de la celda
            if (texto.indexOf("\t") < 0 && texto.replace(/\r?\n$/, "").indexOf("\n") < 0) return;

            e.preventDefault();

            var filas = texto.replace(/\r/g, "").split("\n");
            if (filas.length > 0 && filas[filas.length - 1] === "") filas.pop();

            var valores = filas.map(function (f) { return f.split("\t"); });

            dotnet.invokeMethodAsync(
                "Pegar",
                parseInt(t.dataset.fila, 10),
                parseInt(t.dataset.col, 10),
                valores);
        });
    }
};
