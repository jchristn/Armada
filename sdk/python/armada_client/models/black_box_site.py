from __future__ import annotations

from collections.abc import Mapping
from typing import Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..models.black_box_host_kind_enum import BlackBoxHostKindEnum
from ..models.black_box_phase_enum import BlackBoxPhaseEnum
from ..models.black_box_step_enum import BlackBoxStepEnum
from ..types import UNSET, Unset
from ..wire import camel_names

T = TypeVar("T", bound="BlackBoxSite")

_WIRE_NAMES = camel_names(
    "Phase",
    "Step",
    "HostKind",
    "Host",
    "Component",
    "Method",
    "SourceFile",
    "SourceLine",
    "ArmadaVersion",
    "ArmadaCommit",
)


@_attrs_define
class BlackBoxSite:
    """
    Attributes:
        phase (BlackBoxPhaseEnum):
        step (BlackBoxStepEnum):
        host_kind (BlackBoxHostKindEnum):
        host (None | str | Unset):
        component (None | str | Unset):
        method (None | str | Unset):
        source_file (None | str | Unset):
        source_line (int | None | Unset):
        armada_version (None | str | Unset):
        armada_commit (None | str | Unset):
    """

    phase: BlackBoxPhaseEnum
    step: BlackBoxStepEnum
    host_kind: BlackBoxHostKindEnum
    host: None | str | Unset = UNSET
    component: None | str | Unset = UNSET
    method: None | str | Unset = UNSET
    source_file: None | str | Unset = UNSET
    source_line: int | None | Unset = UNSET
    armada_version: None | str | Unset = UNSET
    armada_commit: None | str | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        phase = self.phase.value

        step = self.step.value

        host_kind = self.host_kind.value

        host: None | str | Unset
        if isinstance(self.host, Unset):
            host = UNSET
        else:
            host = self.host

        component: None | str | Unset
        if isinstance(self.component, Unset):
            component = UNSET
        else:
            component = self.component

        method: None | str | Unset
        if isinstance(self.method, Unset):
            method = UNSET
        else:
            method = self.method

        source_file: None | str | Unset
        if isinstance(self.source_file, Unset):
            source_file = UNSET
        else:
            source_file = self.source_file

        source_line: int | None | Unset
        if isinstance(self.source_line, Unset):
            source_line = UNSET
        else:
            source_line = self.source_line

        armada_version: None | str | Unset
        if isinstance(self.armada_version, Unset):
            armada_version = UNSET
        else:
            armada_version = self.armada_version

        armada_commit: None | str | Unset
        if isinstance(self.armada_commit, Unset):
            armada_commit = UNSET
        else:
            armada_commit = self.armada_commit

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update(
            {
                "Phase": phase,
                "Step": step,
                "HostKind": host_kind,
            }
        )
        if host is not UNSET:
            field_dict["Host"] = host
        if component is not UNSET:
            field_dict["Component"] = component
        if method is not UNSET:
            field_dict["Method"] = method
        if source_file is not UNSET:
            field_dict["SourceFile"] = source_file
        if source_line is not UNSET:
            field_dict["SourceLine"] = source_line
        if armada_version is not UNSET:
            field_dict["ArmadaVersion"] = armada_version
        if armada_commit is not UNSET:
            field_dict["ArmadaCommit"] = armada_commit

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}
        phase = BlackBoxPhaseEnum(d.pop("Phase"))

        step = BlackBoxStepEnum(d.pop("Step"))

        host_kind = BlackBoxHostKindEnum(d.pop("HostKind"))

        def _parse_host(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        host = _parse_host(d.pop("Host", UNSET))

        def _parse_component(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        component = _parse_component(d.pop("Component", UNSET))

        def _parse_method(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        method = _parse_method(d.pop("Method", UNSET))

        def _parse_source_file(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_file = _parse_source_file(d.pop("SourceFile", UNSET))

        def _parse_source_line(data: object) -> int | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(int | None | Unset, data)

        source_line = _parse_source_line(d.pop("SourceLine", UNSET))

        def _parse_armada_version(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_version = _parse_armada_version(d.pop("ArmadaVersion", UNSET))

        def _parse_armada_commit(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        armada_commit = _parse_armada_commit(d.pop("ArmadaCommit", UNSET))

        black_box_site = cls(
            phase=phase,
            step=step,
            host_kind=host_kind,
            host=host,
            component=component,
            method=method,
            source_file=source_file,
            source_line=source_line,
            armada_version=armada_version,
            armada_commit=armada_commit,
        )

        black_box_site.additional_properties = d
        return black_box_site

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
