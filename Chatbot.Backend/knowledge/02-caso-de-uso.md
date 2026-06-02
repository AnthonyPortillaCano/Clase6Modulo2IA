# Caso de uso: Ayuda interna para documentación

Este documento describe cómo usar RAG para crear un asistente interno que responda preguntas sobre la documentación del equipo.

Pasos:
1. Indexar los documentos Markdown del repositorio.
2. Calcular embeddings por documento.
3. Guardar los vectores y metadatos en un índice (o localmente para pruebas).
4. Al recibir una consulta del usuario, obtener los documentos más relevantes y generar la respuesta usando el modelo.

Notas: para pruebas locales la app guarda un archivo `knowledge_vectors.json` con los vectores.
