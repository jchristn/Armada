from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.conversation_question_kind_enum import ConversationQuestionKindEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.conversation_question_option import ConversationQuestionOption


T = TypeVar("T", bound="ConversationQuestion")

_WIRE_NAMES = camel_names(
    "Question",
    "Kind",
    "Options",
    "Header",
    "Recommendation",
)


@_attrs_define
class ConversationQuestion:
    """
    Attributes:
        question (str):
        kind (ConversationQuestionKindEnum):
        options (list[ConversationQuestionOption]):
        header (None | str | Unset):
        recommendation (int | None | Unset):
    """

    question: str
    kind: ConversationQuestionKindEnum
    options: list[ConversationQuestionOption]
    header: None | str | Unset = UNSET
    recommendation: int | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        question = self.question

        kind = self.kind.value

        options = []
        for options_item_data in self.options:
            options_item = options_item_data.to_dict()
            options.append(options_item)

        header: None | str | Unset
        if isinstance(self.header, Unset):
            header = UNSET
        else:
            header = self.header

        recommendation: int | None | Unset
        if isinstance(self.recommendation, Unset):
            recommendation = UNSET
        else:
            recommendation = self.recommendation

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Question": question,
                "Kind": kind,
                "Options": options,
            }
        )
        if header is not UNSET:
            field_dict["Header"] = header
        if recommendation is not UNSET:
            field_dict["Recommendation"] = recommendation

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.conversation_question_option import ConversationQuestionOption  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        question = d.pop("Question")

        kind = ConversationQuestionKindEnum(d.pop("Kind"))

        options = []
        _options = d.pop("Options")
        for options_item_data in _options:
            options_item = ConversationQuestionOption.from_dict(options_item_data)

            options.append(options_item)

        def _parse_header(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        header = _parse_header(d.pop("Header", UNSET))

        def _parse_recommendation(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        recommendation = _parse_recommendation(d.pop("Recommendation", UNSET))

        conversation_question = cls(
            question=question,
            kind=kind,
            options=options,
            header=header,
            recommendation=recommendation,
        )

        conversation_question.additional_properties = d
        return conversation_question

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
