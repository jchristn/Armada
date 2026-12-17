from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.captain_chat_error_code_enum import CaptainChatErrorCodeEnum
from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.captain_chat_metrics import CaptainChatMetrics


T = TypeVar("T", bound="CaptainChatResponse")

_WIRE_NAMES = camel_names(
    "Success",
    "Reply",
    "Metrics",
    "Model",
    "Error",
    "ErrorCode",
    "Thinking",
)


@_attrs_define
class CaptainChatResponse:
    """
    Attributes:
        success (bool):
        reply (str):
        metrics (CaptainChatMetrics):
        model (None | str | Unset):
        error (None | str | Unset):
        error_code (CaptainChatErrorCodeEnum | None | Unset):
        thinking (None | str | Unset):
    """

    success: bool
    reply: str
    metrics: CaptainChatMetrics
    model: None | str | Unset = UNSET
    error: None | str | Unset = UNSET
    error_code: CaptainChatErrorCodeEnum | None | Unset = UNSET
    thinking: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        success = self.success

        reply = self.reply

        metrics = self.metrics.to_dict()

        model: None | str | Unset
        if isinstance(self.model, Unset):
            model = UNSET
        else:
            model = self.model

        error: None | str | Unset
        if isinstance(self.error, Unset):
            error = UNSET
        else:
            error = self.error

        error_code: None | str | Unset
        if isinstance(self.error_code, Unset):
            error_code = UNSET
        elif isinstance(self.error_code, CaptainChatErrorCodeEnum):
            error_code = self.error_code.value
        else:
            error_code = self.error_code

        thinking: None | str | Unset
        if isinstance(self.thinking, Unset):
            thinking = UNSET
        else:
            thinking = self.thinking

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Success": success,
                "Reply": reply,
                "Metrics": metrics,
            }
        )
        if model is not UNSET:
            field_dict["Model"] = model
        if error is not UNSET:
            field_dict["Error"] = error
        if error_code is not UNSET:
            field_dict["ErrorCode"] = error_code
        if thinking is not UNSET:
            field_dict["Thinking"] = thinking

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.captain_chat_metrics import CaptainChatMetrics  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        success = d.pop("Success")

        reply = d.pop("Reply")

        metrics = CaptainChatMetrics.from_dict(d.pop("Metrics"))

        def _parse_model(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        model = _parse_model(d.pop("Model", UNSET))

        def _parse_error(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        error = _parse_error(d.pop("Error", UNSET))

        def _parse_error_code(data: object) -> CaptainChatErrorCodeEnum | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, str):
                    raise TypeError()
                error_code_type_0 = CaptainChatErrorCodeEnum(data)

                return error_code_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CaptainChatErrorCodeEnum | None | Unset, data)

        error_code = _parse_error_code(d.pop("ErrorCode", UNSET))

        def _parse_thinking(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        thinking = _parse_thinking(d.pop("Thinking", UNSET))

        captain_chat_response = cls(
            success=success,
            reply=reply,
            metrics=metrics,
            model=model,
            error=error,
            error_code=error_code,
            thinking=thinking,
        )

        captain_chat_response.additional_properties = d
        return captain_chat_response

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
