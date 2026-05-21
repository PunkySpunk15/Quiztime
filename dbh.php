<?php

require_once "dbh.config.php";

try {
    $pdo = new PDO($dsn, $dbUserName, $dbPassWord);
    $pdo->setAttribute(PDO::ATTR_ERRMODE, PDO::ERRMODE_EXCEPTION);
} catch (PDOException $e) {
    echo "Connection failed: " . $e->getMessage();
}