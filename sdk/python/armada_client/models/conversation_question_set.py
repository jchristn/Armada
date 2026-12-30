from __future__ import annotations

import datetime
from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.conversation_question_state_enum import ConversationQuestionStateEnum
from ..types import UNSET, Unset
from ..wire import camel_names, utc_text

if TYPE_CHECKING:
    from ..models.conversation_question import ConversationQuestion
    from ..models.conversation_question_answer import ConversationQuestionAnswer


T = TypeVar("T", bound="ConversationQuestionSet")

_WIRE_NAMES = camel_names(
    "Id",
    "TenantId",
    "UserId",
    "ConversationId",
    "MessageId",
    "State",
    "Questions",
    "Answers",
    "CreatedUtc",
    "TurnId",
    "EmployeeId",
    "AnswerMessageId",
    "ClosedByUserId",
    "ClosedUtc",
)


@_attrs_define
class ConversationQuestionSet:
    """
    Attributes:
        id (str):
        tenant_id (str):
        user_id (str):
        conversation_id (str):
        message_id (str):
        state (ConversationQuestionStateEnum):
        questions (list[ConversationQuestion]):
        answers (list[ConversationQuestionAnswer]):
        created_utc (datetime.datetime):
        turn_id (None | str | Unset):
        employee_id (None | str | Unset):
        answer_message_id (None | str | Unset):
        closed_by_user_id (None | str | Unset):
        closed_utc (datetime.datetime | None | Unset):
    """

    id: str
    tenant_id: str
    user_id: str
    conversation_id: str
    message_id: str
    state: ConversationQuestionStateEnum
    questions: list[ConversationQuestion]
    answers: list[ConversationQuestionAnswer]
    created_utc: datetime.datetime
    turn_id: None | str | Unset = UNSET
    employee_id: None | str | Unset = UNSET
    answer_message_id: None | str | Unset = UNSET
    closed_by_user_id: None | str | Unset = UNSET
    closed_utc: datetime.datetime | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        id = self.id

        tenant_id = self.tenant_id

        user_id = self.user_id

        conversation_id = self.conversation_id

        message_id = self.message_id

        state = self.state.value

        questions = []
        for questions_item_data in self.questions:
            questions_item = questions_item_data.to_dict()
            questions.append(questions_item)

        answers = []
        for answers_item_data in self.answers:
            answers_item = answers_item_data.to_dict()
            answers.append(answers_item)

        created_utc = utc_text(self.created_utc)

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        employee_id: None | str | Unset
        if isinstance(self.employee_id, Unset):
            employee_id = UNSET
        else:
            employee_id = self.employee_id

        answer_message_id: None | str | Unset
        if isinstance(self.answer_message_id, Unset):
            answer_message_id = UNSET
        else:
            answer_message_id = self.answer_message_id

        closed_by_user_id: None | str | Unset
        if isinstance(self.closed_by_user_id, Unset):
            closed_by_user_id = UNSET
        else:
            closed_by_user_id = self.closed_by_user_id

        closed_utc: None | str | Unset
        if isinstance(self.closed_utc, Unset):
            closed_utc = UNSET
        elif isinstance(self.closed_utc, datetime.datetime):
            closed_utc = utc_text(self.closed_utc)
        else:
            closed_utc = self.closed_utc

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Id": id,
                "TenantId": tenant_id,
                "UserId": user_id,
                "ConversationId": conversation_id,
                "MessageId": message_id,
                "State": state,
                "Questions": questions,
                "Answers": answers,
                "CreatedUtc": created_utc,
            }
        )
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if employee_id is not UNSET:
            field_dict["EmployeeId"] = employee_id
        if answer_message_id is not UNSET:
            field_dict["AnswerMessageId"] = answer_message_id
        if closed_by_user_id is not UNSET:
            field_dict["ClosedByUserId"] = closed_by_user_id
        if closed_utc is not UNSET:
            field_dict["ClosedUtc"] = closed_utc

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.conversation_question import ConversationQuestion  # noqa: PLC0415
        from ..models.conversation_question_answer import ConversationQuestionAnswer  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        id = d.pop("Id")

        tenant_id = d.pop("TenantId")

        user_id = d.pop("UserId")

        conversation_id = d.pop("ConversationId")

        message_id = d.pop("MessageId")

        state = ConversationQuestionStateEnum(d.pop("State"))

        questions = []
        _questions = d.pop("Questions")
        for questions_item_data in _questions:
            questions_item = ConversationQuestion.from_dict(questions_item_data)

            questions.append(questions_item)

        answers = []
        _answers = d.pop("Answers")
        for answers_item_data in _answers:
            answers_item = ConversationQuestionAnswer.from_dict(answers_item_data)

            answers.append(answers_item)

        created_utc = datetime.datetime.fromisoformat(d.pop("CreatedUtc"))

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_employee_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        employee_id = _parse_employee_id(d.pop("EmployeeId", UNSET))

        def _parse_answer_message_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        answer_message_id = _parse_answer_message_id(d.pop("AnswerMessageId", UNSET))

        def _parse_closed_by_user_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        closed_by_user_id = _parse_closed_by_user_id(d.pop("ClosedByUserId", UNSET))

        def _parse_closed_utc(data: object) -> datetime.datetime | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                closed_utc_type_0 = datetime.datetime.fromisoformat(data)

                return closed_utc_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(datetime.datetime | None | Unset, data)

        closed_utc = _parse_closed_utc(d.pop("ClosedUtc", UNSET))

        conversation_question_set = cls(
            id=id,
            tenant_id=tenant_id,
            user_id=user_id,
            conversation_id=conversation_id,
            message_id=message_id,
            state=state,
            questions=questions,
            answers=answers,
            created_utc=created_utc,
            turn_id=turn_id,
            employee_id=employee_id,
            answer_message_id=answer_message_id,
            closed_by_user_id=closed_by_user_id,
            closed_utc=closed_utc,
        )

        conversation_question_set.additional_properties = d
        return conversation_question_set

    @property
    def additional_keys(self) -> list[str]:
        return list(self.additional_properties.keys())

    def __getitem__(self, key: str) -> Any:
        return self.additional_properties[key]

    def __setitem__(self, key: str, value: Any) -> None:
        self.additional_properties[key] = value

    def __delitem__(self, key: str) -> None:
        del self.additional_properties[key]

    def __contains__(self, key: str) -> bool:
        return key in self.additional_properties
