from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.conversation_question_answer_input import ConversationQuestionAnswerInput


T = TypeVar("T", bound="ConversationQuestionAnswerRequest")

_WIRE_NAMES = camel_names(
    "Answers",
)


@_attrs_define
class ConversationQuestionAnswerRequest:
    """
    Attributes:
        answers (list[ConversationQuestionAnswerInput] | Unset):
    """

    answers: list[ConversationQuestionAnswerInput] | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        answers: list[dict[str, Any]] | Unset = UNSET
        if not isinstance(self.answers, Unset):
            answers = []
            for answers_item_data in self.answers:
                answers_item = answers_item_data.to_dict()
                answers.append(answers_item)

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if answers is not UNSET:
            field_dict["Answers"] = answers

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.conversation_question_answer_input import ConversationQuestionAnswerInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        _answers = d.pop("Answers", UNSET)
        answers: list[ConversationQuestionAnswerInput] | Unset = UNSET
        if _answers is not UNSET:
            answers = []
            for answers_item_data in _answers:
                answers_item = ConversationQuestionAnswerInput.from_dict(answers_item_data)

                answers.append(answers_item)

        conversation_question_answer_request = cls(
            answers=answers,
        )

        conversation_question_answer_request.additional_properties = d
        return conversation_question_answer_request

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
