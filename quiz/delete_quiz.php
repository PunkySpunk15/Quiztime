<?php
require_once "../dbh.php";

$quizId = json_decode(file_get_contents('php://input'));
try {
    $query = "DELETE FROM quiz WHERE quiz_id = :quiz_id;";
    $statement = $pdo->prepare($query);
    $statement->execute([":quiz_id" => $quizId]);
    
    echo json_encode(["Quiz with id $quizId successfully deleted"]);
} catch (PDOException $e) {
    echo "Deleting quiz failed: " . $e->getMessage();
}