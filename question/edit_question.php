<?php
require_once "../dbh.php";

$data = json_decode(file_get_contents('php://input'));
try {
    $query = "UPDATE question SET question_text = :question_text, image_path = :image_path WHERE question_id = :question_id;";
    $statement = $pdo->prepare($query);
    $statement->execute([
        ":question_text" => $data->question_text,
        ":image_path" => $data->image_path,
        ":question_id" => $data->question_id
    ]);

    foreach ($data->answers as $answer) {
        $isCorrect = $answer->is_correct ? 1 : 0;
        $query = "UPDATE answer SET answer_text = :answer_text, is_correct = :is_correct WHERE answer_id = :answer_id;";
        $statement = $pdo->prepare($query);
        $statement->execute([
            ":answer_text" => $answer->answer_text,
            ":is_correct" => $answer->is_correct,
            ":answer_id" => $answer->answer_id
        ]);
    }

    echo json_encode(["Question with id $data->question_id edited successfully."]);
} catch (PDOException $e) {
    echo "Editing question failed: " . $e->getMessage();
}