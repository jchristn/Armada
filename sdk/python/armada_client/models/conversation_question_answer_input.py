from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="ConversationQuestionAnswerInput")

_WIRE_NAMES = camel_names(
    "Question",
    "Choices",
    "Text",
)


@_attrs_define
class ConversationQuestionAnswerInput:
    """
    Attributes:
        question (int | Unset):
        choices (list[int] | Unset):
        text (None | str | Unset):
    """

    question: int | Unset = UNSET
    choices: list[int] | Unset = UNSET
    text: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        question = self.question

        choices: list[int] | Unset = UNSET
        if not isinstance(self.choices, Unset):
            choices = self.choices

        text: None | str | Unset
        if isinstance(self.text, Unset):
            text = UNSET
        else:
            text = self.text

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if question is not UNSET:
            field_dict["Question"] = question
        if choices is not UNSET:
            field_dict["Choices"] = choices
        if text is not UNSET:
            field_dict["Text"] = text

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        question = d.pop("Question", UNSET)

        choices = cast(list[int], d.pop("Choices", UNSET))

        def _parse_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        text = _parse_text(d.pop("Text", UNSET))

        conversation_question_answer_input = cls(
            question=question,
            choices=choices,
            text=text,
        )

        conversation_question_answer_input.additional_properties = d
        return conversation_question_answer_input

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
