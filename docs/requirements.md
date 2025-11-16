##Programa

### Estrutura de Pastas

Terá as seguintes "pastas" principais no seu sistema:
- Sócios
- Clientes
- Eventos
- Balanço

## Detalhe de cada Pasta

### Sócios

Cada sócio terá os seguintes campos:
- ID (Número de identificação único – Número de Socio)
- Nome completo
- Cartão de Cidadão
- NIF
- Data de Nascimento
- Morada
- Telemóvel
- Email
- IBAN
- Data de Adesão
- Data de vencimento das quotas
- Valor das quotas (semestral, anual)

### Clientes

Os clientes podem ser identificados com informações semelhantes às de sócios, mas sem a parte das quotas:
- ID (Número de identificação único)
- Nome completo
- Cartão de Cidadão
- NIF
- Data de Nascimento
- Morada
- Telemóvel
- Email
- IBAN

### Eventos

Os eventos podem ser divididos entre:
- Ex: Passeios (Nome)
- Ex: Venda de camisolas
- Outros (Por inserir)
Cada evento teria:
- ID do Evento
- Tipo de Evento (EX: PasseioS, Venda de camisolas, Outro)
- Data do Evento
- Preço Evento (Sócios têm um preço, e clientes têm outro preço)
- Lista de Sócios/Clientes que participam
Exemplo na pasta Evento Venda de Camisolas:
- Teria uma lista de todos os sócios e clientes, com um campo de seleção (caixa de seleção) para marcar quem comprou a camisola.

Exemplo:
Id          Nome             Sócio         Cliente            

 3              João               X
 7             Maria                                  X
10            Pedro               X

### Balanço

Aqui, você terá o Balanço Financeiro composto por:
- Eventos (Entrada): O valor arrecadado por cada evento, vendas de camisolas, passeio, outros)
- Despesas: Custos relacionados a cada evento, itens a inserir por nós exemplo transporte para passeios, custos das camisolas, etc.
- Saldo Total: Um cálculo do saldo entre entradas e saídas para cada evento
- Balanço Financeiro Anual

## Funcionalidades Adicionais

- Lembrete de Vencimento de Quotas e Aniversários
- Possibilidade de enviar um e-mail de lembrete com antecedência de 3 dias antes do vencimento das quotas e aniversários.
- Possibilidade de transferir clientes para sócios e vice-versa.
- Pasta ou subpasta na área de Sócios com a possibilidade de emitir recibo de quotas, e enviá-lo por e-mail. (Opcional)
...
