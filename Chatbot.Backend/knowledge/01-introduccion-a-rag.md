# Introducción a RAG

RAG (Retrieval-Augmented Generation) combina recuperación de documentos con generación de texto. Primero se recuperan fragmentos relevantes de una colección de documentos y luego se usa un modelo generativo para crear la respuesta usando solo ese contexto.

Ventajas:
- Mejora la precisión al referenciar fuentes.
- Permite respuestas actualizadas sin reentrenar el modelo.

Ejemplo: usar vectores de embeddings para encontrar documentos relevantes y luego concatenarlos en el prompt del modelo generativo.
