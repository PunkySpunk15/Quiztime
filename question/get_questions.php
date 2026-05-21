<?php
require_once "../dbh.php";

try {
    $query = "SELECT * FROM question WHERE quiz_id = :quiz_id";
    $statement = $pdo->prepare($query);
    $statement->execute([":quiz_id" => $_GET["quiz_id"]]);
    $result = $statement->fetchAll(PDO::FETCH_ASSOC);

    echo json_encode($result);
} catch (PDOException $e) {
    echo "Getting questions failed: " . $e->getMessage();
}