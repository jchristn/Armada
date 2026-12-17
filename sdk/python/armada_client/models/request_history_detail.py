from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="RequestHistoryDetail")

_WIRE_NAMES = camel_names(
    "RequestHistoryId",
    "RequestBodyTruncated",
    "ResponseBodyTruncated",
    "PathParamsJson",
    "QueryParamsJson",
    "RequestHeadersJson",
    "ResponseHeadersJson",
    "RequestBodyText",
    "ResponseBodyText",
)


@_attrs_define
class RequestHistoryDetail:
    """
    Attributes:
        request_history_id (str):
        request_body_truncated (bool):
        response_body_truncated (bool):
        path_params_json (None | str | Unset):
        query_params_json (None | str | Unset):
        request_headers_json (None | str | Unset):
        response_headers_json (None | str | Unset):
        request_body_text (None | str | Unset):
        response_body_text (None | str | Unset):
    """

    request_history_id: str
    request_body_truncated: bool
    response_body_truncated: bool
    path_params_json: None | str | Unset = UNSET
    query_params_json: None | str | Unset = UNSET
    request_headers_json: None | str | Unset = UNSET
    response_headers_json: None | str | Unset = UNSET
    request_body_text: None | str | Unset = UNSET
    response_body_text: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        request_history_id = self.request_history_id

        request_body_truncated = self.request_body_truncated

        response_body_truncated = self.response_body_truncated

        path_params_json: None | str | Unset
        if isinstance(self.path_params_json, Unset):
            path_params_json = UNSET
        else:
            path_params_json = self.path_params_json

        query_params_json: None | str | Unset
        if isinstance(self.query_params_json, Unset):
            query_params_json = UNSET
        else:
            query_params_json = self.query_params_json

        request_headers_json: None | str | Unset
        if isinstance(self.request_headers_json, Unset):
            request_headers_json = UNSET
        else:
            request_headers_json = self.request_headers_json

        response_headers_json: None | str | Unset
        if isinstance(self.response_headers_json, Unset):
            response_headers_json = UNSET
        else:
            response_headers_json = self.response_headers_json

        request_body_text: None | str | Unset
        if isinstance(self.request_body_text, Unset):
            request_body_text = UNSET
        else:
            request_body_text = self.request_body_text

        response_body_text: None | str | Unset
        if isinstance(self.response_body_text, Unset):
            response_body_text = UNSET
        else:
            response_body_text = self.response_body_text

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "RequestHistoryId": request_history_id,
                "RequestBodyTruncated": request_body_truncated,
                "ResponseBodyTruncated": response_body_truncated,
            }
        )
        if path_params_json is not UNSET:
            field_dict["PathParamsJson"] = path_params_json
        if query_params_json is not UNSET:
            field_dict["QueryParamsJson"] = query_params_json
        if request_headers_json is not UNSET:
            field_dict["RequestHeadersJson"] = request_headers_json
        if response_headers_json is not UNSET:
            field_dict["ResponseHeadersJson"] = response_headers_json
        if request_body_text is not UNSET:
            field_dict["RequestBodyText"] = request_body_text
        if response_body_text is not UNSET:
            field_dict["ResponseBodyText"] = response_body_text

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        request_history_id = d.pop("RequestHistoryId")

        request_body_truncated = d.pop("RequestBodyTruncated")

        response_body_truncated = d.pop("ResponseBodyTruncated")

        def _parse_path_params_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        path_params_json = _parse_path_params_json(d.pop("PathParamsJson", UNSET))

        def _parse_query_params_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        query_params_json = _parse_query_params_json(d.pop("QueryParamsJson", UNSET))

        def _parse_request_headers_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        request_headers_json = _parse_request_headers_json(d.pop("RequestHeadersJson", UNSET))

        def _parse_response_headers_json(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        response_headers_json = _parse_response_headers_json(d.pop("ResponseHeadersJson", UNSET))

        def _parse_request_body_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        request_body_text = _parse_request_body_text(d.pop("RequestBodyText", UNSET))

        def _parse_response_body_text(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        response_body_text = _parse_response_body_text(d.pop("ResponseBodyText", UNSET))

        request_history_detail = cls(
            request_history_id=request_history_id,
            request_body_truncated=request_body_truncated,
            response_body_truncated=response_body_truncated,
            path_params_json=path_params_json,
            query_params_json=query_params_json,
            request_headers_json=request_headers_json,
            response_headers_json=response_headers_json,
            request_body_text=request_body_text,
            response_body_text=response_body_text,
        )

        request_history_detail.additional_properties = d
        return request_history_detail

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
