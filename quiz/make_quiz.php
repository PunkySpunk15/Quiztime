<?php
require_once "../dbh.php";

$data = json_decode(file_get_contents('php://input'));
try {
    $query = "INSERT INTO quiz (quiz_name, description) VALUES (?,?);";
    $statement = $pdo->prepare($query);
    $statement->execute([$data->quiz_name, $data->description]);
    $quizId = $pdo->lastInsertId();

    $questions = $data->questions;
    foreach ($questions as $question) {
        $query = "INSERT INTO question (question_text, image_path, quiz_id) VALUES (?,?,?);";
        $statement = $pdo->prepare($query);
        $statement->execute([$question->question_text, $question->image_path, $quizId]);
        $questionId = $pdo->lastInsertId();

        foreach ($question->answers as $answer) {
            $isCorrect = $answer->is_correct ? 1 : 0;
            $query = "INSERT INTO answer (answer_text, is_correct, question_id) VALUES (?,?,?);";
            $statement = $pdo->prepare($query);
            $statement->execute([$answer->answer_text, $isCorrect, $questionId]);
        }
    }

    echo json_encode(["New quiz made with id $quizId"]);
} catch (PDOException $e) {
    echo "Making quiz failed: " . $e->getMessage();
}