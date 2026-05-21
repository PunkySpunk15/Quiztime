<?php
require_once "../dbh.php";

try {
    $query = "SELECT COUNT(question_id) FROM question WHERE quiz_id = :quiz_id";
    $statement = $pdo->prepare($query);
    $statement->execute([":quiz_id" => $_GET["quiz_id"]]);
    $result = $statement->fetchColumn(0);
    echo json_encode($result);
} catch (PDOException $e) {
    echo "Getting question amount failed: " . $e->getMessage();
}