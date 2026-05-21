<?php
require_once "../dbh.php";

try {
    $query = "SELECT * FROM quiz";
    $statement = $pdo->prepare($query);
    $statement->execute();
    $result = $statement->fetchAll(PDO::FETCH_ASSOC);

    echo json_encode($result);
} catch (PDOException $e) {
    echo "Getting quizzes failed: " . $e->getMessage();
}