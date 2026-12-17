from __future__ import annotations

from collections.abc import Mapping
from typing import TYPE_CHECKING, Any, TypeVar, cast

from attrs import define as _attrs_define
from attrs import field as _attrs_field

from ..types import UNSET, Unset
from ..wire import camel_names

if TYPE_CHECKING:
    from ..models.check_run_coverage_metric_input import CheckRunCoverageMetricInput


T = TypeVar("T", bound="CheckRunCoverageSummaryInput")

_WIRE_NAMES = camel_names(
    "Format",
    "SourcePath",
    "Lines",
    "Branches",
    "Functions",
    "Statements",
)


@_attrs_define
class CheckRunCoverageSummaryInput:
    """
    Attributes:
        format_ (None | str | Unset):
        source_path (None | str | Unset):
        lines (CheckRunCoverageMetricInput | None | Unset):
        branches (CheckRunCoverageMetricInput | None | Unset):
        functions (CheckRunCoverageMetricInput | None | Unset):
        statements (CheckRunCoverageMetricInput | None | Unset):
    """

    format_: None | str | Unset = UNSET
    source_path: None | str | Unset = UNSET
    lines: CheckRunCoverageMetricInput | None | Unset = UNSET
    branches: CheckRunCoverageMetricInput | None | Unset = UNSET
    functions: CheckRunCoverageMetricInput | None | Unset = UNSET
    statements: CheckRunCoverageMetricInput | None | Unset = UNSET
    additional_properties: dict[str, Any] = _attrs_field(init=False, factory=dict)

    def to_dict(self) -> dict[str, Any]:
        from ..models.check_run_coverage_metric_input import CheckRunCoverageMetricInput  # noqa: PLC0415

        format_: None | str | Unset
        if isinstance(self.format_, Unset):
            format_ = UNSET
        else:
            format_ = self.format_

        source_path: None | str | Unset
        if isinstance(self.source_path, Unset):
            source_path = UNSET
        else:
            source_path = self.source_path

        lines: dict[str, Any] | None | Unset
        if isinstance(self.lines, Unset):
            lines = UNSET
        elif isinstance(self.lines, CheckRunCoverageMetricInput):
            lines = self.lines.to_dict()
        else:
            lines = self.lines

        branches: dict[str, Any] | None | Unset
        if isinstance(self.branches, Unset):
            branches = UNSET
        elif isinstance(self.branches, CheckRunCoverageMetricInput):
            branches = self.branches.to_dict()
        else:
            branches = self.branches

        functions: dict[str, Any] | None | Unset
        if isinstance(self.functions, Unset):
            functions = UNSET
        elif isinstance(self.functions, CheckRunCoverageMetricInput):
            functions = self.functions.to_dict()
        else:
            functions = self.functions

        statements: dict[str, Any] | None | Unset
        if isinstance(self.statements, Unset):
            statements = UNSET
        elif isinstance(self.statements, CheckRunCoverageMetricInput):
            statements = self.statements.to_dict()
        else:
            statements = self.statements

        field_dict: dict[str, Any] = {}
        field_dict.update(self.additional_properties)
        field_dict.update({})
        if format_ is not UNSET:
            field_dict["Format"] = format_
        if source_path is not UNSET:
            field_dict["SourcePath"] = source_path
        if lines is not UNSET:
            field_dict["Lines"] = lines
        if branches is not UNSET:
            field_dict["Branches"] = branches
        if functions is not UNSET:
            field_dict["Functions"] = functions
        if statements is not UNSET:
            field_dict["Statements"] = statements

        return field_dict

    @classmethod
    def from_dict(cls: type[T], src_dict: Mapping[str, Any]) -> T:
        from ..models.check_run_coverage_metric_input import CheckRunCoverageMetricInput  # noqa: PLC0415

        d = {_WIRE_NAMES.get(key, key): value for key, value in src_dict.items()}

        def _parse_format_(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        format_ = _parse_format_(d.pop("Format", UNSET))

        def _parse_source_path(data: object) -> None | str | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            return cast(None | str | Unset, data)

        source_path = _parse_source_path(d.pop("SourcePath", UNSET))

        def _parse_lines(data: object) -> CheckRunCoverageMetricInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                lines_type_0 = CheckRunCoverageMetricInput.from_dict(data)

                return lines_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunCoverageMetricInput | None | Unset, data)

        lines = _parse_lines(d.pop("Lines", UNSET))

        def _parse_branches(data: object) -> CheckRunCoverageMetricInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                branches_type_0 = CheckRunCoverageMetricInput.from_dict(data)

                return branches_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunCoverageMetricInput | None | Unset, data)

        branches = _parse_branches(d.pop("Branches", UNSET))

        def _parse_functions(data: object) -> CheckRunCoverageMetricInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                functions_type_0 = CheckRunCoverageMetricInput.from_dict(data)

                return functions_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunCoverageMetricInput | None | Unset, data)

        functions = _parse_functions(d.pop("Functions", UNSET))

        def _parse_statements(data: object) -> CheckRunCoverageMetricInput | None | Unset:
            if data is None:
                return data
            if isinstance(data, Unset):
                return data
            try:
                if not isinstance(data, dict):
                    raise TypeError()
                statements_type_0 = CheckRunCoverageMetricInput.from_dict(data)

                return statements_type_0
            except (TypeError, ValueError, AttributeError, KeyError):
                pass
            return cast(CheckRunCoverageMetricInput | None | Unset, data)

        statements = _parse_statements(d.pop("Statements", UNSET))

        check_run_coverage_summary_input = cls(
            format_=format_,
            source_path=source_path,
            lines=lines,
            branches=branches,
            functions=functions,
            statements=statements,
        )

        check_run_coverage_summary_input.additional_properties = d
        return check_run_coverage_summary_input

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
