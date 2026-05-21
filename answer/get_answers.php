<?php
require_once "../dbh.php";

try {
    $query = "SELECT * FROM answer WHERE question_id = :question_id";
    $statement = $pdo->prepare($query);
    $statement->execute([":question_id" => $_GET["question_id"]]);
    $result = $statement->fetchAll(PDO::FETCH_ASSOC);

    echo json_encode($result);
} catch (PDOException $e) {
    echo "Getting answers failed: " . $e->getMessage();
}