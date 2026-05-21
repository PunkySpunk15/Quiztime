<?php
require_once "../dbh.php";

$data = json_decode(file_get_contents('php://input'));
try {
    $query = "INSERT INTO question (question_text, image_path, quiz_id) VALUES (?,?,?);";
    $statement = $pdo->prepare($query);
    $statement->execute([$data->question_text, $data->image_path, $_GET["quiz_id"]]);
    $questionId = $pdo->lastInsertId();

    foreach ($data->answers as $answer) {
        $isCorrect = $answer->is_correct ? 1 : 0;
        $query = "INSERT INTO answer (answer_text, is_correct, question_id) VALUES (?,?,?);";
        $statement = $pdo->prepare($query);
        $statement->execute([$answer->answer_text, $isCorrect, $questionId]);
    }

    echo json_encode(["New quiz made with id $questionId"]);
} catch (PDOException $e) {
    echo "Making quiz failed: " . $e->getMessage();
}