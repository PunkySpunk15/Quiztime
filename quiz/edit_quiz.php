<?php
require_once "../dbh.php";

$data = json_decode(file_get_contents('php://input'));
try {
    $query = "UPDATE quiz SET quiz_name = :quiz_name, description = :description WHERE quiz_id = :quiz_id;";
    $statement = $pdo->prepare($query);
    $statement->execute([
        ":quiz_name" => $data->quiz_name,
        ":description" => $data->description,
        ":quiz_id" => $data->quiz_id
    ]);

    echo json_encode(["Quiz edited with id $data->quiz_id"]);
} catch (PDOException $e) {
    echo "Editing quiz failed: " . $e->getMessage();
}