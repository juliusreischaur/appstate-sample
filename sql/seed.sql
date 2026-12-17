INSERT INTO tasks (id, title, done) VALUES
    (1, 'Buy milk', FALSE),
    (2, 'Reply to Alex', TRUE),
    (3, 'Take out the trash', FALSE);

SELECT setval('tasks_id_seq', (SELECT MAX(id) FROM tasks));
