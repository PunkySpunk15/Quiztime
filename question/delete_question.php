<?php
require_once "../dbh.php";

$questionId = json_decode(file_get_contents('php://input'));
try {
    $query = "DELETE FROM question WHERE question_id = :question_id;";
    $statement = $pdo->prepare($query);
    $statement->execute([":question_id" => $questionId]);
    
    echo json_encode(["Question with id $questionId successfully deleted"]);
} catch (PDOException $e) {
    echo "Deleting question failed: " . $e->getMessage();
}