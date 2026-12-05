# Pacote de mod v1

ZIP com `manifest.json` na raiz e conteúdo dentro de `content/`. Não inclua uma pasta extra envolvendo o pacote.

```json
{
  "schemaVersion": 1,
  "id": "autor.minha-pintura",
  "name": "Minha pintura",
  "author": "Autor",
  "version": "0.1.0",
  "game": "f1-23",
  "description": "Descrição do mod",
  "files": [
    {
      "source": "content/pintura.erp",
      "target": "2023_asset_groups/caminho-real-do-arquivo.erp",
      "sha256": "SUBSTITUIR_PELO_HASH_SHA256_DO_ARQUIVO"
    }
  ]
}
```

O destino acima é ilustrativo: use o caminho real relativo à raiz do F1 23. O hash precisa conter 64 caracteres hexadecimais. Para calculá-lo: `Get-FileHash .\content\pintura.erp -Algorithm SHA256`.

IDs aceitam letras minúsculas ASCII, números, ponto, hífen e sublinhado (até 80 caracteres, começando com letra ou número). Caminhos usam `/`, não podem ser absolutos, conter `..`, componentes vazios, nomes reservados do Windows ou fluxos NTFS. Destinos duplicados são rejeitados. Mods de código (`.exe`, `.dll`, `.asi`, scripts) não são suportados. O importador verifica todos os caminhos do ZIP, extrai apenas recursos declarados, verifica hashes e só depois publica o mod na biblioteca.

Limites iniciais: ZIP com até 20.000 entradas, 2 GiB descompactados e manifesto de até 1 MiB. Uma segunda importação do mesmo ID é rejeitada. SHA-256 confirma integridade em relação ao manifesto; não autentica o autor.
