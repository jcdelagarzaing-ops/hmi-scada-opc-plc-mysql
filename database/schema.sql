CREATE DATABASE IF NOT EXISTS scada;
USE scada;

CREATE TABLE IF NOT EXISTS registro_timer (
    id_registro INT AUTO_INCREMENT PRIMARY KEY,
    tiempo_preset INT NOT NULL,
    tiempo_acumulado INT NOT NULL,
    fecha_registro TIMESTAMP DEFAULT CURRENT_TIMESTAMP
);
