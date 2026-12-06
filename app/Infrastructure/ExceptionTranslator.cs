using System;
using Npgsql;

namespace BarberBooking.Infrastructure;

/// <summary>Преобразование технических исключений в понятные пользователю сообщения.</summary>
public static class ExceptionTranslator
{
    public static string Translate(Exception ex)
    {
        switch (ex)
        {
            case ValidationException validation:
                return validation.Message;

            case PostgresException pg:
                return TranslatePostgres(pg);

            case NpgsqlException or TimeoutException:
                return "Не удалось подключиться к базе данных PostgreSQL. " +
                       "Проверьте, что сервер PostgreSQL запущен, и параметры подключения в настройках.";

            case UnauthorizedAccessException:
                return "Нет доступа к файлу. Проверьте права на папку.";
        }

        return "Произошла ошибка: " + ex.Message;
    }

    private static string TranslatePostgres(PostgresException pg) => pg.SqlState switch
    {
        "23P01" when pg.ConstraintName == "ex_appointments_barber_slot" =>
            "Это время у выбранного барбера уже занято. Выберите другой слот.",

        "23P01" when pg.ConstraintName == "ex_appointments_client_slot" =>
            "У клиента уже есть запись на это время. Выберите другое время.",

        "23P01" => "Выбранное время пересекается с существующей записью.",

        "23505" when pg.ConstraintName == "ux_users_login" || pg.ConstraintName == "ux_users_login_lower" =>
            "Пользователь с таким логином уже существует.",

        "23505" when pg.ConstraintName == "ux_barbers_name" =>
            "Барбер с таким именем уже существует.",

        "23505" when pg.ConstraintName == "ux_services_name" =>
            "Услуга с таким названием уже существует.",

        "23505" => "Такая запись уже существует. Проверьте уникальность полей.",

        "23503" => "Нельзя удалить запись: с ней связаны другие данные (записи на приём).",

        "23514" when pg.ConstraintName == "ck_appointments_slot" =>
            "Время вне расписания: запись возможна с 09:00 до 20:00 с шагом 30 минут.",

        "23514" when pg.ConstraintName == "ck_appointments_working_hours" =>
            "Услуга не помещается в рабочий день: барбершоп закрывается в 20:00.",

        "23514" => "Данные не соответствуют ограничениям базы данных.",

        "22P02" or "22007" or "22008" => "Некорректный формат данных.",

        "28P01" => "Неверное имя пользователя или пароль PostgreSQL.",

        "3D000" => "База данных не найдена. Нажмите «Создать базу данных» в настройках подключения.",

        "42P01" => "В базе данных отсутствуют таблицы. Выполните инициализацию базы.",

        "53300" => "Слишком много подключений к базе данных. Попробуйте позже.",

        "08001" or "08006" =>
            "Нет соединения с PostgreSQL. Проверьте, что сервер PostgreSQL запущен.",

        "57014" => "Запрос к базе данных был отменён по тайм-ауту.",

        _ => $"Ошибка базы данных: {pg.MessageText}"
    };
}
