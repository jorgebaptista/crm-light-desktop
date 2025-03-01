DROP TABLE IF EXISTS Socios;
DROP TABLE IF EXISTS Clientes;
DROP TABLE IF EXISTS Eventos;
DROP TABLE IF EXISTS EventoSocios;
DROP TABLE IF EXISTS EventoClientes;
DROP TABLE IF EXISTS BalancoEvento;
DROP TABLE IF EXISTS BalancoAnual;

CREATE TABLE Socios (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    NomeCompleto TEXT NOT NULL,
    CartaoCidadao TEXT,
    NIF TEXT,
    DataNascimento DATE,
    Morada TEXT,
    Telemovel TEXT,
    Email TEXT,
    IBAN TEXT,
    DataAdesao DATE,
    DataVencimentoQuotas DATE,
    ValorQuotas INTEGER
);

CREATE TABLE Clientes (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    NomeCompleto TEXT NOT NULL,
    CartaoCidadao TEXT,
    NIF TEXT,
    DataNascimento DATE,
    Morada TEXT,
    Telemovel TEXT,
    Email TEXT,
    IBAN TEXT
);

CREATE TABLE Eventos (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    TipoEvento TEXT NOT NULL,
    DataEvento DATE NOT NULL,
    PrecoSocio INTEGER NOT NULL,  -- ? Store in cents (e.g., 1999 for €19.99)
    PrecoCliente INTEGER NOT NULL
);

CREATE TABLE EventoSocios (
    EventoId INTEGER NOT NULL,
    SocioId INTEGER NOT NULL,
    PRIMARY KEY (EventoId, SocioId),
    FOREIGN KEY (EventoId) REFERENCES Eventos(ID) ON DELETE CASCADE,
    FOREIGN KEY (SocioId) REFERENCES Socios(ID) ON DELETE CASCADE
);

CREATE TABLE EventoClientes (
    EventoId INTEGER NOT NULL,
    ClienteId INTEGER NOT NULL,
    PRIMARY KEY (EventoId, ClienteId),
    FOREIGN KEY (EventoId) REFERENCES Eventos(ID) ON DELETE CASCADE,
    FOREIGN KEY (ClienteId) REFERENCES Clientes(ID) ON DELETE CASCADE
);

CREATE TABLE BalancoEvento (
    ID INTEGER PRIMARY KEY AUTOINCREMENT,
    EventoId INTEGER NOT NULL,
    Entradas INTEGER NOT NULL,
    Despesas INTEGER NOT NULL,
    SaldoTotal REAL GENERATED ALWAYS AS (Entradas - Despesas) STORED,
    FOREIGN KEY (EventoId) REFERENCES Eventos(ID) ON DELETE CASCADE
);

CREATE TABLE BalancoAnual (
    Ano INTEGER PRIMARY KEY,
    TotalEntradas INTEGER NOT NULL,
    TotalDespesas INTEGER NOT NULL,
    SaldoTotal INTEGER GENERATED ALWAYS AS (TotalEntradas - TotalDespesas) STORED
);

CREATE INDEX idx_socio_email ON Socios(Email);
CREATE INDEX idx_cliente_email ON Clientes(Email);
CREATE INDEX idx_evento_data ON Eventos(DataEvento);
