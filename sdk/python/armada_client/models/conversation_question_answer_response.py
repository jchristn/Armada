from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.conversation_question_set import ConversationQuestionSet


T = TypeVar("T", bound="ConversationQuestionAnswerResponse")

_WIRE_NAMES = camel_names(
    "QuestionSet",
    "MessageId",
    "TurnId",
    "QueuePosition",
)


@_attrs_define
class ConversationQuestionAnswerResponse:
    """
    Attributes:
        question_set (ConversationQuestionSet):
        message_id (str):
        turn_id (None | str | Unset):
        queue_position (int | None | Unset):
    """

    question_set: ConversationQuestionSet
    message_id: str
    turn_id: None | str | Unset = UNSET
    queue_position: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        question_set = self.question_set.to_dict()

        message_id = self.message_id

        turn_id: None | str | Unset
        if isinstance(self.turn_id, Unset):
            turn_id = UNSET
        else:
            turn_id = self.turn_id

        queue_position: int | None | Unset
        if isinstance(self.queue_position, Unset):
            queue_position = UNSET
        else:
            queue_position = self.queue_position

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "QuestionSet": question_set,
                "MessageId": message_id,
            }
        )
        if turn_id is not UNSET:
            field_dict["TurnId"] = turn_id
        if queue_position is not UNSET:
            field_dict["QueuePosition"] = queue_position

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.conversation_question_set import ConversationQuestionSet  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        question_set = ConversationQuestionSet.from_dict(d.pop("QuestionSet"))

        message_id = d.pop("MessageId")

        def _parse_turn_id(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        turn_id = _parse_turn_id(d.pop("TurnId", UNSET))

        def _parse_queue_position(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        queue_position = _parse_queue_position(d.pop("QueuePosition", UNSET))

        conversation_question_answer_response = cls(
            question_set=question_set,
            message_id=message_id,
            turn_id=turn_id,
            queue_position=queue_position,
        )

        conversation_question_answer_response.additional_properties = d
        return conversation_question_answer_response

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
