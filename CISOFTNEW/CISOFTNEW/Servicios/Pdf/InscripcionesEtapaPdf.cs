using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace CISOFTNEW.Servicios.Pdf
{
    /// <summary>Un curso (grupo) del reporte con sus alumnos inscritos.</summary>
    public record CursoInscrito(Grupo Grupo, List<AlumnoInscrito> Alumnos)
    {
        /// <summary>Código del curso ("20260801"); si el grupo no tiene, su nombre.</summary>
        public string Curso => Grupo.Codigo > 0 ? Grupo.Codigo.ToString() : Grupo.Nombre;
    }

    /// <summary>
    /// Reporte "Inscripciones por etapas": por cada curso del periodo, su nivel, horario y profesor,
    /// la lista de alumnos (matrícula y nombre) y cuántos son; al final el total.
    /// Copia el formato del reporte del sistema anterior (inspo/bocetos de pantallas/ejemplo_inscripciones_etapa.pdf).
    /// </summary>
    public class InscripcionesEtapaPdf : IDocument
    {
        // Anchos de las columnas, tomados del reporte original
        private const float AnchoCurso = 117;
        private const float AnchoNivel = 62;
        private const float AnchoHora = 80;
        private const float AnchoMatricula = 73;

        private readonly string _etapa;
        private readonly IReadOnlyList<CursoInscrito> _cursos;
        private readonly DateTime _generado;

        public InscripcionesEtapaPdf(string etapa, IReadOnlyList<CursoInscrito> cursos, DateTime generado)
        {
            _etapa = etapa;
            _cursos = cursos;
            _generado = generado;
        }

        public DocumentMetadata GetMetadata() => new()
        {
            Title = $"Inscripciones por etapas {_etapa}",
            Author = PlantillaPdf.Empresa,
            CreationDate = _generado
        };

        public void Compose(IDocumentContainer documento)
        {
            documento.Page(pagina =>
            {
                pagina.Size(PageSizes.Letter);
                pagina.MarginTop(20);
                pagina.MarginBottom(30);
                pagina.MarginLeft(18);
                pagina.MarginRight(22);
                pagina.DefaultTextStyle(t => t.FontFamily(PlantillaPdf.Fuente).FontSize(9));

                pagina.Header().Element(Encabezado);
                pagina.Content().Element(Contenido);
                pagina.Footer().Element(c => PlantillaPdf.Pie(c, _generado));
            });
        }

        private void Encabezado(IContainer contenedor)
        {
            contenedor.Column(col =>
            {
                // El logotipo y el título solo van en la primera hoja; los nombres de columna en todas
                col.Item()
                    .ShowOnce()
                    .PaddingBottom(6)
                    .Element(c => PlantillaPdf.Encabezado(c, "INSCRIPCIONES POR ETAPAS", derecha => derecha
                        .Text(t =>
                        {
                            t.Span("ETAPA:  ").FontSize(11).Bold();
                            t.Span(_etapa).FontSize(13);
                        })));

                col.Item().Row(fila =>
                {
                    fila.ConstantItem(AnchoCurso).Text("Curso").FontSize(10).Bold();
                    fila.ConstantItem(AnchoNivel).Text("Nivel").FontSize(10).Bold();
                    fila.ConstantItem(AnchoHora * 2).AlignCenter().Text("Horario").FontSize(10).Bold();
                    fila.RelativeItem().PaddingLeft(12).Text("Profesor").FontSize(10).Bold();
                });

                col.Item().PaddingTop(3).LineHorizontal(1).LineColor(Colors.Black);
            });
        }

        private void Contenido(IContainer contenedor)
        {
            contenedor.Column(col =>
            {
                foreach (var curso in _cursos)
                {
                    // Que el renglón del curso no quede solo al final de una hoja, separado de sus alumnos
                    col.Item().EnsureSpace(60).Element(c => RenglonCurso(c, curso.Curso, curso.Grupo));

                    foreach (var alumno in curso.Alumnos)
                    {
                        col.Item().Row(fila =>
                        {
                            fila.ConstantItem(AnchoMatricula).Text(alumno.Id.ToString());
                            fila.RelativeItem().Text(alumno.Nombre);
                        });
                    }

                    col.Item().Element(c => Cantidad(c, "Cant.:", curso.Alumnos.Count, negrita: false));
                }

                // Total de inscripciones (un alumno inscrito en dos cursos cuenta dos veces, como en el original)
                col.Item().PaddingTop(10).AlignRight().Width(95).LineHorizontal(1).LineColor(Colors.Black);
                col.Item().Element(c => Cantidad(c, "Total:", _cursos.Sum(x => x.Alumnos.Count), negrita: true));
            });
        }

        private static void RenglonCurso(IContainer contenedor, string curso, Grupo grupo)
        {
            contenedor.PaddingTop(4).Column(col =>
            {
                col.Item().PaddingBottom(6).DefaultTextStyle(t => t.Bold()).Row(fila =>
                {
                    fila.ConstantItem(AnchoCurso).Text(curso);
                    fila.ConstantItem(AnchoNivel).Text(grupo.Nivel);
                    fila.ConstantItem(AnchoHora).Text(PlantillaPdf.Hora(grupo.HoraInicio));
                    fila.ConstantItem(AnchoHora).Text(PlantillaPdf.Hora(grupo.HoraFin));
                    fila.RelativeItem().PaddingLeft(12).Text(grupo.Maestro.ToUpperInvariant());
                });

                col.Item().PaddingBottom(4).LineHorizontal(1).LineColor(Colors.Black);
            });
        }

        private static void Cantidad(IContainer contenedor, string etiqueta, int cantidad, bool negrita)
        {
            contenedor.PaddingTop(2).PaddingBottom(4).Row(fila =>
            {
                fila.RelativeItem();

                var texto = fila.ConstantItem(45).Text(etiqueta);
                var numero = fila.ConstantItem(28).AlignRight().Text(cantidad.ToString());

                if (negrita)
                {
                    texto.Bold();
                    numero.Bold();
                }
            });
        }
    }
}
